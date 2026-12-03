using AutoMapper;
using GYM.BLL.Repositories.Interfaces;
using GYM.DAL.Models;
using GYM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GYM.Controllers
{
    [Authorize]
    public class PlanController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<PlanController> _logger;

        public PlanController(IUnitOfWork unitOfWork, IMapper mapper, ILogger<PlanController> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<IActionResult> Index(
            string? searchTerm = null,
            string? status = null,
            string? duration = null,
            string? sortBy = "price_asc",
            int pageNumber = 1,
            int pageSize = 6)
        {
            var plans = await _unitOfWork.Plans.GetAllAsync();
            var viewModels = _mapper.Map<IEnumerable<PlanViewModel>>(plans).AsQueryable();

            // 1. Search by Name or Description
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLower();
                viewModels = viewModels.Where(p =>
                    (!string.IsNullOrEmpty(p.Name) && p.Name.ToLower().Contains(term)) ||
                    (!string.IsNullOrEmpty(p.Description) && p.Description.ToLower().Contains(term)));
            }

            // 2. Filter by Status
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (status.Equals("active", StringComparison.OrdinalIgnoreCase))
                {
                    viewModels = viewModels.Where(p => p.IsActive);
                }
                else if (status.Equals("inactive", StringComparison.OrdinalIgnoreCase))
                {
                    viewModels = viewModels.Where(p => !p.IsActive);
                }
            }

            // 3. Filter by Duration
            if (!string.IsNullOrWhiteSpace(duration))
            {
                viewModels = duration.ToLower() switch
                {
                    "short" => viewModels.Where(p => p.DurationDays <= 30),
                    "medium" => viewModels.Where(p => p.DurationDays > 30 && p.DurationDays <= 90),
                    "long" => viewModels.Where(p => p.DurationDays > 90),
                    _ => viewModels
                };
            }

            // 4. Sort
            viewModels = sortBy?.ToLower() switch
            {
                "price_desc" => viewModels.OrderByDescending(p => p.Price),
                "name_asc" => viewModels.OrderBy(p => p.Name),
                "duration_asc" => viewModels.OrderBy(p => p.DurationDays),
                "duration_desc" => viewModels.OrderByDescending(p => p.DurationDays),
                _ => viewModels.OrderBy(p => p.Price)
            };

            var model = PaginatedList<PlanViewModel>.Create(viewModels, pageNumber, pageSize);

            ViewBag.SearchTerm = searchTerm;
            ViewBag.Status = status;
            ViewBag.Duration = duration;
            ViewBag.SortBy = sortBy ?? "price_asc";

            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            var model = new PlanViewModel
            {
                DurationDays = 30,
                IsActive = true
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PlanViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Failed to create plan. Please correct the validation errors.";
                return View(model);
            }

            // Check if plan name already exists
            var existingPlan = await _unitOfWork.Plans.GetFirstOrDefaultAsync(p => p.Name.ToLower() == model.PlanName.Trim().ToLower());
            if (existingPlan != null)
            {
                ModelState.AddModelError(nameof(model.PlanName), "A plan with this name already exists.");
                TempData["ErrorMessage"] = "A plan with this name already exists.";
                return View(model);
            }

            var plan = _mapper.Map<Plan>(model);
            plan.CreatedAt = DateTime.UtcNow;
            plan.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.Plans.AddAsync(plan);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Plan '{PlanName}' (ID: {Id}, Price: {Price}, Duration: {Duration} days) created by {User}",
                plan.Name, plan.Id, plan.Price, plan.DurationDays, User.Identity?.Name);

            TempData["SuccessMessage"] = $"Plan '{plan.Name}' was created successfully!";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var plan = await _unitOfWork.Plans.GetFirstOrDefaultAsync(p => p.Id == id);
            if (plan == null)
            {
                TempData["ErrorMessage"] = "Plan not found.";
                return NotFound();
            }

            var model = _mapper.Map<PlanViewModel>(plan);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var plan = await _unitOfWork.Plans.GetFirstOrDefaultAsync(p => p.Id == id);
            if (plan == null)
            {
                TempData["ErrorMessage"] = "Plan not found.";
                return NotFound();
            }

            var model = _mapper.Map<PlanViewModel>(plan);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PlanViewModel model)
        {
            var plan = await _unitOfWork.Plans.GetFirstOrDefaultAsync(p => p.Id == id, "Memberships");
            if (plan == null)
            {
                TempData["ErrorMessage"] = "Plan not found.";
                return NotFound();
            }

            // Business Rule: Cannot edit plan that has active memberships
            var now = DateTime.Now;
            bool hasActiveMemberships = plan.Memberships.Any(m => m.EndDate > now);
            if (hasActiveMemberships)
            {
                ModelState.AddModelError("WrongData", "Cannot edit this plan because it currently has active memberships.");
                model.Name = plan.Name;
                return View(model);
            }

            if (!ModelState.IsValid)
            {
                model.Name = plan.Name;
                return View(model);
            }

            plan.Description = model.Description;
            plan.DurationDays = model.DurationDays;
            plan.Price = model.Price;
            plan.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Plans.Update(plan);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Plan ID {Id} ('{PlanName}') updated by {User}", plan.Id, plan.Name, User.Identity?.Name);

            TempData["SuccessMessage"] = "Plan updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(int id)
        {
            var plan = await _unitOfWork.Plans.GetFirstOrDefaultAsync(p => p.Id == id, "Memberships");
            if (plan == null)
            {
                TempData["ErrorMessage"] = "Plan not found.";
                return NotFound();
            }

            // Business Rule: Cannot deactivate plan that has active memberships
            var now = DateTime.Now;
            if (plan.IsActive && plan.Memberships.Any(m => m.EndDate > now))
            {
                _logger.LogWarning("Deactivation aborted: Plan ID {Id} ('{PlanName}') has active memberships.", plan.Id, plan.Name);
                TempData["ErrorMessage"] = "Cannot deactivate this plan because it currently has active memberships!";
                return RedirectToAction(nameof(Index));
            }

            plan.IsActive = !plan.IsActive;
            plan.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Plans.Update(plan);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Plan ID {Id} ('{PlanName}') status changed to IsActive={IsActive} by {User}", plan.Id, plan.Name, plan.IsActive, User.Identity?.Name);

            TempData["SuccessMessage"] = "Plan status updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var plan = await _unitOfWork.Plans.GetFirstOrDefaultAsync(p => p.Id == id, "Memberships");
            if (plan == null)
            {
                TempData["ErrorMessage"] = "Plan not found.";
                return NotFound();
            }

            var model = _mapper.Map<PlanViewModel>(plan);
            return View(model);
        }

        [HttpPost]
        [ActionName("DeleteConfirmed")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var plan = await _unitOfWork.Plans.GetFirstOrDefaultAsync(p => p.Id == id, "Memberships");
            if (plan == null)
            {
                TempData["ErrorMessage"] = "Plan not found.";
                return NotFound();
            }

            // Business Rule: Cannot delete plan with active memberships
            var now = DateTime.Now;
            if (plan.Memberships.Any(m => m.EndDate > now))
            {
                _logger.LogWarning("Deletion aborted: Plan ID {Id} ('{PlanName}') has active memberships.", plan.Id, plan.Name);
                TempData["ErrorMessage"] = $"Cannot delete plan '{plan.Name}' because it currently has active member subscriptions!";
                return RedirectToAction(nameof(Index));
            }

            if (plan.Memberships.Any())
            {
                _logger.LogWarning("Deletion aborted: Plan ID {Id} ('{PlanName}') has existing membership history.", plan.Id, plan.Name);
                TempData["ErrorMessage"] = $"Cannot delete plan '{plan.Name}' because members have enrolled in it previously. You can deactivate it instead to preserve membership history.";
                return RedirectToAction(nameof(Index));
            }

            _unitOfWork.Plans.Delete(plan);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Plan ID {Id} ('{PlanName}') deleted by {User}", plan.Id, plan.Name, User.Identity?.Name);

            TempData["SuccessMessage"] = $"Plan '{plan.Name}' was deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
