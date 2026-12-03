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
    public class MemberSessionController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<MemberSessionController> _logger;

        public MemberSessionController(IUnitOfWork unitOfWork, IMapper mapper, ILogger<MemberSessionController> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
        }

        private async Task PopulateBookingDropdownAsync(CreateBookingViewModel model)
        {
            var now = DateTime.Now;
            var session = await _unitOfWork.Sessions.GetFirstOrDefaultAsync(s => s.Id == model.SessionId, "Bookings");
            var bookedMemberIds = session?.Bookings.Select(b => b.MemberId).ToHashSet() ?? new HashSet<int>();

            // Business Rule: Member must have Active Membership
            var allMembers = await _unitOfWork.Members.GetAllAsync("Memberships");
            var eligibleMembers = allMembers
                .Where(m => m.Memberships.Any(ms => ms.EndDate > now) && !bookedMemberIds.Contains(m.Id))
                .OrderBy(m => m.Name)
                .ToList();

            model.AvailableMembers = eligibleMembers.Select(m => new SelectListItem
            {
                Value = m.Id.ToString(),
                Text = $"{m.Name} ({m.Phone})"
            }).ToList();
        }

        [Route("MemberSession")]
        [Route("MemberSession/Index")]
        public async Task<IActionResult> Index(
            string? searchTerm = null,
            int? categoryId = null,
            int? trainerId = null,
            string? sortBy = "date_asc",
            int upcomingPage = 1,
            int ongoingPage = 1,
            int pageSize = 6)
        {
            var now = DateTime.Now;
            var sessions = await _unitOfWork.Sessions.GetAllAsync("Category", "Trainer", "Bookings");
            var query = sessions.AsQueryable();

            // 1. Search by Description, Category Name, Trainer Name
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLower();
                query = query.Where(s =>
                    (!string.IsNullOrEmpty(s.Description) && s.Description.ToLower().Contains(term)) ||
                    (s.Category != null && !string.IsNullOrEmpty(s.Category.CategoryName) && s.Category.CategoryName.ToLower().Contains(term)) ||
                    (s.Trainer != null && !string.IsNullOrEmpty(s.Trainer.Name) && s.Trainer.Name.ToLower().Contains(term)));
            }

            // 2. Filter by Category
            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(s => s.CategoryId == categoryId.Value);
            }

            // 3. Filter by Trainer
            if (trainerId.HasValue && trainerId.Value > 0)
            {
                query = query.Where(s => s.TrainerId == trainerId.Value);
            }

            var allViewModels = _mapper.Map<IEnumerable<MemberSessionViewModel>>(query).ToList();

            var upcomingQuery = allViewModels.Where(s => s.StartDate > now).AsQueryable();
            var ongoingQuery = allViewModels.Where(s => s.StartDate <= now && s.EndDate >= now).AsQueryable();

            // 4. Sort
            upcomingQuery = sortBy?.ToLower() switch
            {
                "date_desc" => upcomingQuery.OrderByDescending(s => s.StartDate),
                "available_desc" => upcomingQuery.OrderByDescending(s => s.AvailableSlots),
                "capacity_desc" => upcomingQuery.OrderByDescending(s => s.Capacity),
                _ => upcomingQuery.OrderBy(s => s.StartDate)
            };

            ongoingQuery = sortBy?.ToLower() switch
            {
                "date_desc" => ongoingQuery.OrderByDescending(s => s.StartDate),
                "available_desc" => ongoingQuery.OrderByDescending(s => s.AvailableSlots),
                "capacity_desc" => ongoingQuery.OrderByDescending(s => s.Capacity),
                _ => ongoingQuery.OrderBy(s => s.StartDate)
            };

            var model = new MemberSessionIndexViewModel
            {
                UpcomingSessions = PaginatedList<MemberSessionViewModel>.Create(upcomingQuery, upcomingPage, pageSize),
                OngoingSessions = PaginatedList<MemberSessionViewModel>.Create(ongoingQuery, ongoingPage, pageSize)
            };

            var categories = await _unitOfWork.Categories.GetAllAsync();
            var trainers = await _unitOfWork.Trainers.GetAllAsync();

            ViewBag.Categories = categories.OrderBy(c => c.CategoryName).ToList();
            ViewBag.Trainers = trainers.OrderBy(t => t.Name).ToList();
            ViewBag.SearchTerm = searchTerm;
            ViewBag.CategoryId = categoryId;
            ViewBag.TrainerId = trainerId;
            ViewBag.SortBy = sortBy ?? "date_asc";

            return View(model);
        }

        [HttpGet]
        [Route("MemberSession/Create/{sessionId:int?}")]
        public async Task<IActionResult> Create(int? sessionId)
        {
            if (!sessionId.HasValue)
            {
                TempData["ErrorMessage"] = "Please select a session to book.";
                return RedirectToAction(nameof(Index));
            }

            var session = await _unitOfWork.Sessions.GetFirstOrDefaultAsync(s => s.Id == sessionId.Value);
            if (session == null)
            {
                TempData["ErrorMessage"] = "Session not found.";
                return RedirectToAction(nameof(Index));
            }

            var model = new CreateBookingViewModel
            {
                SessionId = sessionId.Value
            };

            await PopulateBookingDropdownAsync(model);
            return View(model);
        }

        [HttpPost]
        [Route("MemberSession/Create/{sessionId:int?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateBookingViewModel model)
        {
            var now = DateTime.Now;
            var session = await _unitOfWork.Sessions.GetFirstOrDefaultAsync(s => s.Id == model.SessionId, "Bookings");
            if (session == null)
            {
                ModelState.AddModelError(string.Empty, "Selected session does not exist.");
                return View(model);
            }

            // Business Rule: Booking is only for future sessions
            if (session.StartDate <= now)
            {
                ModelState.AddModelError(string.Empty, "You can only book upcoming future sessions.");
            }

            // Business Rule: Session has available capacity
            if (session.Bookings.Count >= session.Capacity)
            {
                ModelState.AddModelError(string.Empty, "This session has reached its full capacity.");
            }

            // Business Rule: Cannot book the same session twice
            if (session.Bookings.Any(b => b.MemberId == model.MemberId))
            {
                ModelState.AddModelError(string.Empty, "Member has already booked this session.");
            }

            // Business Rule: Member must have Active Membership
            var member = await _unitOfWork.Members.GetFirstOrDefaultAsync(m => m.Id == model.MemberId, "Memberships");
            if (member == null || !member.Memberships.Any(ms => ms.EndDate > now))
            {
                ModelState.AddModelError(string.Empty, "Member must have an active membership to book a session.");
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Booking failed. Please check the requirements.";
                await PopulateBookingDropdownAsync(model);
                return View(model);
            }

            var booking = new Booking
            {
                MemberId = model.MemberId,
                SessionId = model.SessionId,
                BookingDate = DateTime.UtcNow,
                IsAttended = false,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Bookings.AddAsync(booking);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Booking created: Member ID {MemberId} ('{MemberName}') booked Session ID {SessionId} by {User}",
                model.MemberId, member!.Name, model.SessionId, User.Identity?.Name);

            TempData["SuccessMessage"] = $"Session booked successfully for '{member!.Name}'!";
            return RedirectToAction(nameof(GetMembersForUpcomingSession), new { sessionId = model.SessionId });
        }

        [HttpGet]
        [Route("MemberSession/GetMembersForUpcomingSession/{sessionId:int}")]
        public async Task<IActionResult> GetMembersForUpcomingSession(
            int sessionId,
            string? searchTerm = null,
            string? sortBy = "date_desc",
            int pageNumber = 1,
            int pageSize = 6)
        {
            var session = await _unitOfWork.Sessions.GetFirstOrDefaultAsync(
                s => s.Id == sessionId,
                "Category", "Trainer", "Bookings.Member");

            if (session == null)
            {
                TempData["ErrorMessage"] = "Session not found.";
                return RedirectToAction(nameof(Index));
            }

            var allMembers = session.Bookings.Select(b => new BookingMemberItemViewModel
            {
                MemberId = b.MemberId,
                SessionId = b.SessionId,
                MemberName = b.Member?.Name ?? "Unknown",
                MemberPhone = b.Member?.Phone ?? "",
                BookingDate = b.BookingDate,
                IsAttended = b.IsAttended
            }).AsQueryable();

            // Search by Name or Phone
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLower();
                allMembers = allMembers.Where(m =>
                    (!string.IsNullOrEmpty(m.MemberName) && m.MemberName.ToLower().Contains(term)) ||
                    (!string.IsNullOrEmpty(m.MemberPhone) && m.MemberPhone.ToLower().Contains(term)));
            }

            // Sort
            allMembers = sortBy?.ToLower() switch
            {
                "date_asc" => allMembers.OrderBy(m => m.BookingDate),
                "name_asc" => allMembers.OrderBy(m => m.MemberName),
                "name_desc" => allMembers.OrderByDescending(m => m.MemberName),
                _ => allMembers.OrderByDescending(m => m.BookingDate)
            };

            var filteredList = allMembers.ToList();
            var paginatedMembers = PaginatedList<BookingMemberItemViewModel>.Create(filteredList, pageNumber, pageSize);

            var model = new MemberSessionViewModel
            {
                SessionId = session.Id,
                CategoryName = session.Category?.CategoryName,
                Description = session.Description,
                TrainerName = session.Trainer?.Name,
                StartDate = session.StartDate,
                EndDate = session.EndDate,
                Capacity = session.Capacity,
                BookedSlots = session.Bookings.Count,
                Members = filteredList,
                PaginatedMembers = paginatedMembers
            };

            ViewBag.SearchTerm = searchTerm;
            ViewBag.SortBy = sortBy ?? "date_desc";

            return View(model);
        }

        [HttpGet]
        [Route("MemberSession/GetMembersForOngoingSessions/{sessionId:int}")]
        public async Task<IActionResult> GetMembersForOngoingSessions(
            int sessionId,
            string? searchTerm = null,
            string? attendance = null,
            string? sortBy = "name_asc",
            int pageNumber = 1,
            int pageSize = 6)
        {
            var session = await _unitOfWork.Sessions.GetFirstOrDefaultAsync(
                s => s.Id == sessionId,
                "Category", "Trainer", "Bookings.Member");

            if (session == null)
            {
                TempData["ErrorMessage"] = "Session not found.";
                return RedirectToAction(nameof(Index));
            }

            var allMembers = session.Bookings.Select(b => new BookingMemberItemViewModel
            {
                MemberId = b.MemberId,
                SessionId = b.SessionId,
                MemberName = b.Member?.Name ?? "Unknown",
                MemberPhone = b.Member?.Phone ?? "",
                BookingDate = b.BookingDate,
                IsAttended = b.IsAttended
            }).AsQueryable();

            // Search by Name or Phone
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLower();
                allMembers = allMembers.Where(m =>
                    (!string.IsNullOrEmpty(m.MemberName) && m.MemberName.ToLower().Contains(term)) ||
                    (!string.IsNullOrEmpty(m.MemberPhone) && m.MemberPhone.ToLower().Contains(term)));
            }

            // Filter by Attendance
            if (!string.IsNullOrWhiteSpace(attendance))
            {
                if (attendance.Equals("attended", StringComparison.OrdinalIgnoreCase))
                {
                    allMembers = allMembers.Where(m => m.IsAttended);
                }
                else if (attendance.Equals("absent", StringComparison.OrdinalIgnoreCase))
                {
                    allMembers = allMembers.Where(m => !m.IsAttended);
                }
            }

            // Sort
            allMembers = sortBy?.ToLower() switch
            {
                "name_desc" => allMembers.OrderByDescending(m => m.MemberName),
                "date_desc" => allMembers.OrderByDescending(m => m.BookingDate),
                "date_asc" => allMembers.OrderBy(m => m.BookingDate),
                _ => allMembers.OrderBy(m => m.MemberName)
            };

            var filteredList = allMembers.ToList();
            var paginatedMembers = PaginatedList<BookingMemberItemViewModel>.Create(filteredList, pageNumber, pageSize);

            var model = new MemberSessionViewModel
            {
                SessionId = session.Id,
                CategoryName = session.Category?.CategoryName,
                Description = session.Description,
                TrainerName = session.Trainer?.Name,
                StartDate = session.StartDate,
                EndDate = session.EndDate,
                Capacity = session.Capacity,
                BookedSlots = session.Bookings.Count,
                Members = filteredList,
                PaginatedMembers = paginatedMembers
            };

            ViewBag.SearchTerm = searchTerm;
            ViewBag.Attendance = attendance;
            ViewBag.SortBy = sortBy ?? "name_asc";

            return View(model);
        }

        [HttpPost]
        [Route("MemberSession/Cancel")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int memberId, int sessionId)
        {
            var now = DateTime.Now;
            var booking = await _unitOfWork.Bookings.GetFirstOrDefaultAsync(
                b => b.MemberId == memberId && b.SessionId == sessionId,
                "Session");

            if (booking == null)
            {
                TempData["ErrorMessage"] = "Booking not found.";
                return RedirectToAction(nameof(Index));
            }

            // Business Rule: Cancelling only for future sessions
            if (booking.Session != null && booking.Session.StartDate <= now)
            {
                TempData["ErrorMessage"] = "Cannot cancel booking for ongoing or past sessions.";
                return RedirectToAction(nameof(GetMembersForUpcomingSession), new { sessionId });
            }

            _unitOfWork.Bookings.Delete(booking);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Booking cancelled: Member ID {MemberId} for Session ID {SessionId} by {User}", memberId, sessionId, User.Identity?.Name);

            TempData["SuccessMessage"] = "Booking cancelled successfully.";
            return RedirectToAction(nameof(GetMembersForUpcomingSession), new { sessionId });
        }

        [HttpPost]
        [Route("MemberSession/MarkAttendance")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAttendance(int memberId, int sessionId)
        {
            var now = DateTime.Now;
            var booking = await _unitOfWork.Bookings.GetFirstOrDefaultAsync(
                b => b.MemberId == memberId && b.SessionId == sessionId,
                "Session");

            if (booking == null)
            {
                TempData["ErrorMessage"] = "Booking not found.";
                return RedirectToAction(nameof(GetMembersForOngoingSessions), new { sessionId });
            }

            // Business Rule: Marking attendance only for ongoing sessions (StartDate <= Now && EndDate >= Now)
            if (booking.Session == null || booking.Session.StartDate > now || booking.Session.EndDate < now)
            {
                _logger.LogWarning("Attendance marking rejected: Session ID {SessionId} is not currently ongoing.", sessionId);
                TempData["ErrorMessage"] = "Attendance can only be marked for currently ongoing sessions!";
                return RedirectToAction(nameof(GetMembersForOngoingSessions), new { sessionId });
            }

            booking.IsAttended = true;
            booking.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Bookings.Update(booking);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Attendance marked: Member ID {MemberId} attended Session ID {SessionId} (Recorded by {User})", memberId, sessionId, User.Identity?.Name);

            TempData["SuccessMessage"] = "Attendance marked successfully.";
            return RedirectToAction(nameof(GetMembersForOngoingSessions), new { sessionId });
        }
    }
}
