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
    public class MemberPlanController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<MemberPlanController> _logger;

        public MemberPlanController(IUnitOfWork unitOfWork, IMapper mapper, ILogger<MemberPlanController> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
        }

        private async Task PopulateDropdownsAsync(MembershipViewModel model)
        {
            var now = DateTime.Now;
            var allMembers = await _unitOfWork.Members.GetAllAsync("Memberships");

            // Filter members that do NOT have an active membership
            var availableMembers = allMembers
                .Where(m => !m.Memberships.Any(ms => ms.EndDate > now))
                .OrderBy(m => m.Name)
                .ToList();

            model.AvailableMembers = availableMembers.Select(m => new SelectListItem
            {
                Value = m.Id.ToString(),
                Text = $"{m.Name} ({m.Phone})"
            }).ToList();

            var activePlans = await _unitOfWork.Plans.FindAsync(p => p.IsActive);
            var orderedPlans = activePlans.OrderBy(p => p.Price).ToList();
            model.AvailablePlans = orderedPlans.Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.Name} — {p.Price:0.##} EGP ({p.DurationDays} Days)"
            }).ToList();

            ViewBag.PlanDurations = orderedPlans.ToDictionary(p => p.Id, p => p.DurationDays);
        }

        [Route("MemberPlan")]
        [Route("Membership")]
        [Route("MemberPlan/Index")]
        [Route("Membership/Index")]
        public async Task<IActionResult> Index(
            string? searchTerm = null,
            int? planId = null,
            string? status = "Active",
            string? sortBy = "newest",
            int pageNumber = 1,
            int pageSize = 6)
        {
            var now = DateTime.Now;
            var memberships = await _unitOfWork.Memberships.GetAllAsync("Member", "Plan");
            var query = memberships.AsQueryable();

            // 1. Status Filter
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (status.Equals("Active", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(m => m.StartDate <= now && m.EndDate > now);
                }
                else if (status.Equals("Upcoming", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(m => m.StartDate > now);
                }
                else if (status.Equals("Expired", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(m => m.EndDate <= now);
                }
            }
            else
            {
                query = query.Where(m => m.EndDate > now);
                status = "AllActive";
            }

            // 2. Plan Filter
            if (planId.HasValue && planId.Value > 0)
            {
                query = query.Where(m => m.PlanId == planId.Value);
            }

            // 3. Search Term (Member Name, Phone, or Plan Name)
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLower();
                query = query.Where(m =>
                    (m.Member != null && !string.IsNullOrEmpty(m.Member.Name) && m.Member.Name.ToLower().Contains(term)) ||
                    (m.Member != null && !string.IsNullOrEmpty(m.Member.Phone) && m.Member.Phone.ToLower().Contains(term)) ||
                    (m.Plan != null && !string.IsNullOrEmpty(m.Plan.Name) && m.Plan.Name.ToLower().Contains(term))
                );
            }

            // 4. Sorting
            query = sortBy?.ToLower() switch
            {
                "oldest" => query.OrderBy(m => m.StartDate),
                "expiring_soon" => query.OrderBy(m => m.EndDate),
                "expiring_latest" => query.OrderByDescending(m => m.EndDate),
                "name_asc" => query.OrderBy(m => m.Member != null ? m.Member.Name : string.Empty),
                "name_desc" => query.OrderByDescending(m => m.Member != null ? m.Member.Name : string.Empty),
                "plan_asc" => query.OrderBy(m => m.Plan != null ? m.Plan.Name : string.Empty),
                _ => query.OrderByDescending(m => m.StartDate)
            };

            var viewModels = _mapper.Map<IEnumerable<MembershipViewModel>>(query);
            var model = PaginatedList<MembershipViewModel>.Create(viewModels, pageNumber, pageSize);

            var allPlans = await _unitOfWork.Plans.GetAllAsync();
            ViewBag.Plans = allPlans.OrderBy(p => p.Name).ToList();
            ViewBag.SearchTerm = searchTerm;
            ViewBag.PlanId = planId;
            ViewBag.Status = status;
            ViewBag.SortBy = sortBy ?? "newest";

            return View(model);
        }

        [HttpGet]
        [Route("MemberPlan/Create")]
        [Route("Membership/Create")]
        public async Task<IActionResult> Create()
        {
            var model = new MembershipViewModel();
            await PopulateDropdownsAsync(model);
            return View(model);
        }

        [HttpPost]
        [Route("MemberPlan/Create")]
        [Route("Membership/Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MembershipViewModel model)
        {
            var now = DateTime.Now;
            var member = await _unitOfWork.Members.GetFirstOrDefaultAsync(m => m.Id == model.MemberId, "Memberships");
            if (member == null)
            {
                ModelState.AddModelError(nameof(model.MemberId), "Please select a valid member.");
            }

            var plan = await _unitOfWork.Plans.GetFirstOrDefaultAsync(p => p.Id == model.PlanId);
            if (plan == null)
            {
                ModelState.AddModelError(nameof(model.PlanId), "Please select a valid plan.");
            }
            else if (!plan.IsActive)
            {
                // Business Rule: Plan must be active
                ModelState.AddModelError(nameof(model.PlanId), "The selected plan is currently inactive.");
            }

            // Set StartDate (defaults to today if not provided)
            var startDate = model.StartDate == DateTime.MinValue ? DateTime.Today : model.StartDate.Date;
            var endDate = startDate.AddDays(plan != null ? plan.DurationDays : 0);

            // Business Rule: Member cannot have an overlapping membership during the chosen period
            if (member != null && plan != null)
            {
                var hasOverlap = member.Memberships.Any(ms => ms.StartDate < endDate && ms.EndDate > startDate);
                if (hasOverlap)
                {
                    ModelState.AddModelError(nameof(model.MemberId), "This member already has an active or scheduled membership during the selected period.");
                }
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Failed to create membership. Please check errors.";
                await PopulateDropdownsAsync(model);
                return View(model);
            }

            // Check if composite key record already exists (e.g. expired previous subscription of same plan)
            var existingMembership = await _unitOfWork.Memberships.GetFirstOrDefaultAsync(
                m => m.MemberId == model.MemberId && m.PlanId == model.PlanId);

            if (existingMembership != null)
            {
                existingMembership.StartDate = startDate;
                existingMembership.EndDate = endDate;
                existingMembership.UpdatedAt = DateTime.UtcNow;
                _unitOfWork.Memberships.Update(existingMembership);
            }
            else
            {
                var membership = new Membership
                {
                    MemberId = model.MemberId,
                    PlanId = model.PlanId,
                    StartDate = startDate,
                    EndDate = endDate,
                    CreatedAt = DateTime.UtcNow
                };
                await _unitOfWork.Memberships.AddAsync(membership);
            }

            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Membership enrolled: Member ID {MemberId} ('{MemberName}') subscribed to Plan ID {PlanId} ('{PlanName}') from {StartDate:yyyy-MM-dd} until {EndDate:yyyy-MM-dd} by {User}",
                model.MemberId, member!.Name, model.PlanId, plan!.Name, startDate, endDate, User.Identity?.Name);

            TempData["SuccessMessage"] = $"Membership created successfully for '{member!.Name}' ({plan.Name}) valid from {startDate:MMM dd, yyyy} until {endDate:MMM dd, yyyy}!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Route("MemberPlan/Cancel")]
        [Route("Membership/Cancel")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var now = DateTime.Now;
            var membership = await _unitOfWork.Memberships.GetFirstOrDefaultAsync(m => m.MemberId == id && m.EndDate > now);
            if (membership == null)
            {
                _logger.LogWarning("Membership cancellation failed: No active membership found for member ID {MemberId}", id);
                TempData["ErrorMessage"] = "Active membership not found or already expired.";
                return RedirectToAction(nameof(Index));
            }

            // Business Rule: Cancellation is only allowed for an Active membership
            membership.EndDate = now; // Expire immediately
            membership.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Memberships.Update(membership);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Membership for Member ID {MemberId} cancelled by {User}", id, User.Identity?.Name);

            TempData["SuccessMessage"] = "Membership cancelled successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
