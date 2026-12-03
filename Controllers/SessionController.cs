using AutoMapper;
using GYM.BLL.Repositories.Interfaces;
using GYM.DAL.Models;
using GYM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GYM.Controllers
{
    [Authorize]
    public class SessionController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<SessionController> _logger;

        public SessionController(IUnitOfWork unitOfWork, IMapper mapper, ILogger<SessionController> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
        }

        private async Task PopulateDropdownsAsync(SessionViewModel model)
        {
            var categories = await _unitOfWork.Categories.GetAllAsync();
            model.AvailableCategories = categories.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.CategoryName
            }).ToList();

            var trainers = await _unitOfWork.Trainers.GetAllAsync();
            model.AvailableTrainers = trainers.Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = $"{t.Name} ({t.Specialties})"
            }).ToList();
        }

        private async Task PopulateEditDropdownsAsync(UpdateSessionViewModel model)
        {
            var trainers = await _unitOfWork.Trainers.GetAllAsync();
            model.AvailableTrainers = trainers.Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = $"{t.Name} ({t.Specialties})"
            }).ToList();
            ViewBag.Trainers = model.AvailableTrainers;
        }

        public async Task<IActionResult> Index(
            string? searchTerm = null,
            int? categoryId = null,
            int? trainerId = null,
            string? status = null,
            string? sortBy = "date_desc",
            int pageNumber = 1,
            int pageSize = 6)
        {
            var sessions = await _unitOfWork.Sessions.GetAllAsync("Category", "Trainer", "Bookings");
            var viewModels = _mapper.Map<IEnumerable<SessionViewModel>>(sessions).AsQueryable();

            // 1. Search by Description, Category, or Trainer
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLower();
                viewModels = viewModels.Where(s =>
                    (!string.IsNullOrEmpty(s.Description) && s.Description.ToLower().Contains(term)) ||
                    (!string.IsNullOrEmpty(s.CategoryName) && s.CategoryName.ToLower().Contains(term)) ||
                    (!string.IsNullOrEmpty(s.TrainerName) && s.TrainerName.ToLower().Contains(term)));
            }

            // 2. Filter by Category
            if (categoryId.HasValue && categoryId.Value > 0)
            {
                viewModels = viewModels.Where(s => s.CategoryId == categoryId.Value);
            }

            // 3. Filter by Trainer
            if (trainerId.HasValue && trainerId.Value > 0)
            {
                viewModels = viewModels.Where(s => s.TrainerId == trainerId.Value);
            }

            // 4. Filter by Status (Upcoming, Ongoing, Completed)
            if (!string.IsNullOrWhiteSpace(status))
            {
                viewModels = viewModels.Where(s => s.Status.Equals(status, StringComparison.OrdinalIgnoreCase));
            }

            // 5. Sort
            viewModels = sortBy?.ToLower() switch
            {
                "date_asc" => viewModels.OrderBy(s => s.StartDate),
                "capacity_desc" => viewModels.OrderByDescending(s => s.Capacity),
                "capacity_asc" => viewModels.OrderBy(s => s.Capacity),
                "available_desc" => viewModels.OrderByDescending(s => s.AvailableSlots),
                _ => viewModels.OrderByDescending(s => s.StartDate)
            };

            var model = PaginatedList<SessionViewModel>.Create(viewModels, pageNumber, pageSize);

            var categories = await _unitOfWork.Categories.GetAllAsync();
            var trainers = await _unitOfWork.Trainers.GetAllAsync();

            ViewBag.Categories = categories.ToList();
            ViewBag.Trainers = trainers.ToList();
            ViewBag.SearchTerm = searchTerm;
            ViewBag.CategoryId = categoryId;
            ViewBag.TrainerId = trainerId;
            ViewBag.Status = status;
            ViewBag.SortBy = sortBy ?? "date_desc";

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new SessionViewModel
            {
                Capacity = 20,
                StartDate = DateTime.Now.AddDays(1).Date.AddHours(18),
                EndDate = DateTime.Now.AddDays(1).Date.AddHours(19)
            };
            await PopulateDropdownsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SessionViewModel model)
        {
            // Business Rule: EndDate > StartDate
            if (model.EndDate <= model.StartDate)
            {
                ModelState.AddModelError(nameof(model.EndDate), "Session End Date & Time must be after Start Date & Time.");
            }

            // Business Rule: Capacity 1 to 25
            if (model.Capacity < 1 || model.Capacity > 25)
            {
                ModelState.AddModelError(nameof(model.Capacity), "Capacity must be between 1 and 25.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(model);
                return View(model);
            }

            var session = new Session
            {
                CategoryId = model.CategoryId,
                TrainerId = model.TrainerId,
                Description = model.Description,
                Capacity = model.Capacity,
                StartDate = model.StartDate,
                EndDate = model.EndDate,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Sessions.AddAsync(session);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Session ID {Id} created (Category ID: {CategoryId}, Trainer ID: {TrainerId}, Date: {StartDate:yyyy-MM-dd HH:mm}) by {User}",
                session.Id, session.CategoryId, session.TrainerId, session.StartDate, User.Identity?.Name);

            TempData["SuccessMessage"] = "Session created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var session = await _unitOfWork.Sessions.GetFirstOrDefaultAsync(s => s.Id == id, "Category", "Trainer", "Bookings");
            if (session == null)
            {
                TempData["ErrorMessage"] = "Session not found.";
                return NotFound();
            }

            var model = _mapper.Map<SessionViewModel>(session);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var session = await _unitOfWork.Sessions.GetFirstOrDefaultAsync(s => s.Id == id, "Category", "Trainer");
            if (session == null)
            {
                TempData["ErrorMessage"] = "Session not found.";
                return NotFound();
            }

            var model = _mapper.Map<UpdateSessionViewModel>(session);
            await PopulateEditDropdownsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(UpdateSessionViewModel model)
        {
            var session = await _unitOfWork.Sessions.GetFirstOrDefaultAsync(s => s.Id == model.Id);
            if (session == null)
            {
                TempData["ErrorMessage"] = "Session not found.";
                return NotFound();
            }

            // Business Rule: EndDate > StartDate
            if (model.EndDate <= model.StartDate)
            {
                ModelState.AddModelError(nameof(model.EndDate), "Session End Date & Time must be after Start Date & Time.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateEditDropdownsAsync(model);
                return View(model);
            }

            session.TrainerId = model.TrainerId;
            session.Description = model.Description;
            session.StartDate = model.StartDate;
            session.EndDate = model.EndDate;
            session.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Sessions.Update(session);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Session ID {Id} updated successfully by {User}", session.Id, User.Identity?.Name);

            TempData["SuccessMessage"] = "Session updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var session = await _unitOfWork.Sessions.GetFirstOrDefaultAsync(s => s.Id == id, "Category", "Trainer");
            if (session == null)
            {
                TempData["ErrorMessage"] = "Session not found.";
                return NotFound();
            }

            var model = _mapper.Map<SessionViewModel>(session);
            return View(model);
        }

        [HttpPost]
        [ActionName("DeleteConfirmed")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var session = await _unitOfWork.Sessions.GetFirstOrDefaultAsync(s => s.Id == id);
            if (session == null)
            {
                TempData["ErrorMessage"] = "Session not found.";
                return NotFound();
            }

            // Business Rule: Cannot delete session whose date is in the future
            if (session.StartDate > DateTime.Now)
            {
                _logger.LogWarning("Deletion aborted: Session ID {Id} scheduled in the future ({StartDate:yyyy-MM-dd HH:mm})", session.Id, session.StartDate);
                TempData["ErrorMessage"] = "Cannot delete a session whose scheduled date is in the future!";
                return RedirectToAction(nameof(Index));
            }

            _unitOfWork.Sessions.Delete(session);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Session ID {Id} deleted successfully by {User}", session.Id, User.Identity?.Name);

            TempData["SuccessMessage"] = "Session deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
