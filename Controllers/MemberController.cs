using System.Text.RegularExpressions;
using AutoMapper;
using GYM.BLL.Repositories.Interfaces;
using GYM.DAL.Models;
using GYM.DAL.Models.Enums;
using GYM.Helpers;
using GYM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GYM.Controllers
{
    [Authorize]
    public class MemberController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<MemberController> _logger;

        public MemberController(IUnitOfWork unitOfWork, IMapper mapper, ILogger<MemberController> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<IActionResult> Index(
            string? searchTerm = null,
            string? gender = null,
            string? planStatus = null,
            string? sortBy = "newest",
            int pageNumber = 1,
            int pageSize = 6)
        {
            var members = await _unitOfWork.Members.GetAllAsync("Memberships.Plan");
            var viewModels = _mapper.Map<IEnumerable<MemberViewModel>>(members).AsQueryable();

            // 1. Search by Name, Email, or Phone
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLower();
                viewModels = viewModels.Where(m =>
                    (!string.IsNullOrEmpty(m.Name) && m.Name.ToLower().Contains(term)) ||
                    (!string.IsNullOrEmpty(m.Email) && m.Email.ToLower().Contains(term)) ||
                    (!string.IsNullOrEmpty(m.Phone) && m.Phone.Contains(term)));
            }

            // 2. Filter by Gender
            if (!string.IsNullOrWhiteSpace(gender) && Enum.TryParse<Gender>(gender, true, out var parsedGender))
            {
                viewModels = viewModels.Where(m => m.Gender == parsedGender);
            }

            // 3. Filter by Plan Status
            if (!string.IsNullOrWhiteSpace(planStatus))
            {
                if (planStatus.Equals("active", StringComparison.OrdinalIgnoreCase))
                {
                    viewModels = viewModels.Where(m => !string.IsNullOrEmpty(m.ActivePlanName) && !m.ActivePlanName.Equals("No Active Plan", StringComparison.OrdinalIgnoreCase));
                }
                else if (planStatus.Equals("none", StringComparison.OrdinalIgnoreCase))
                {
                    viewModels = viewModels.Where(m => string.IsNullOrEmpty(m.ActivePlanName) || m.ActivePlanName.Equals("No Active Plan", StringComparison.OrdinalIgnoreCase));
                }
            }

            // 4. Sort
            viewModels = sortBy?.ToLower() switch
            {
                "name_asc" => viewModels.OrderBy(m => m.Name),
                "name_desc" => viewModels.OrderByDescending(m => m.Name),
                "email_asc" => viewModels.OrderBy(m => m.Email),
                "oldest" => viewModels.OrderBy(m => m.JoinDate),
                _ => viewModels.OrderByDescending(m => m.JoinDate)
            };

            var model = PaginatedList<MemberViewModel>.Create(viewModels, pageNumber, pageSize);

            ViewBag.SearchTerm = searchTerm;
            ViewBag.Gender = gender;
            ViewBag.PlanStatus = planStatus;
            ViewBag.SortBy = sortBy ?? "newest";

            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new MemberViewModel
            {
                DateOfBirth = new DateTime(2000, 1, 1)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMember(MemberViewModel model)
        {
            // Business Rule: Validate Egyptian phone
            if (!Regex.IsMatch(model.Phone ?? "", @"^(010|011|012|015)\d{8}$"))
            {
                ModelState.AddModelError(nameof(model.Phone), "Phone number must be a valid 11-digit Egyptian phone number starting with 010, 011, 012, or 015.");
            }

            // Business Rule: Unique Email and Phone
            var existingEmail = await _unitOfWork.Members.GetFirstOrDefaultAsync(m => m.Email == model.Email);
            if (existingEmail != null)
            {
                ModelState.AddModelError(nameof(model.Email), "A member with this email already exists.");
            }

            var existingPhone = await _unitOfWork.Members.GetFirstOrDefaultAsync(m => m.Phone == model.Phone);
            if (existingPhone != null)
            {
                ModelState.AddModelError(nameof(model.Phone), "A member with this phone number already exists.");
            }

            // Business Rule: Health record is required upon registration
            if (model.Height <= 0 || model.Weight <= 0 || string.IsNullOrWhiteSpace(model.BloodType))
            {
                ModelState.AddModelError(string.Empty, "Health Record data (Height, Weight, Blood Type) is required.");
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Member Failed To Create. Please correct validation errors.";
                return View("Create", model);
            }

            if (model.PhotoFile != null && model.PhotoFile.Length > 0)
            {
                try
                {
                    model.Photo = DocumentSettings.UploadFile(model.PhotoFile, "members");
                }
                catch (ArgumentException ex)
                {
                    ModelState.AddModelError(nameof(model.PhotoFile), ex.Message);
                    TempData["ErrorMessage"] = ex.Message;
                    return View("Create", model);
                }
                catch (Exception)
                {
                    ModelState.AddModelError(nameof(model.PhotoFile), "An error occurred while uploading the photo. Please try again.");
                    TempData["ErrorMessage"] = "Failed to upload photo.";
                    return View("Create", model);
                }
            }

            var member = _mapper.Map<Member>(model);
            member.JoinDate = DateTime.UtcNow;
            member.CreatedAt = DateTime.UtcNow;

            await _unitOfWork.Members.AddAsync(member);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Member {Name} (ID: {Id}) created successfully by {User}", member.Name, member.Id, User.Identity?.Name);

            TempData["SuccessMessage"] = "Member created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> MemberDetails(int id)
        {
            var member = await _unitOfWork.Members.GetFirstOrDefaultAsync(m => m.Id == id, "Memberships.Plan");
            if (member == null)
            {
                TempData["ErrorMessage"] = "Member not found.";
                return NotFound();
            }

            var model = _mapper.Map<MemberViewModel>(member);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> HealthRecordDetails(int id)
        {
            var member = await _unitOfWork.Members.GetFirstOrDefaultAsync(m => m.Id == id);
            if (member == null)
            {
                TempData["ErrorMessage"] = "Member not found.";
                return NotFound();
            }

            var model = _mapper.Map<MemberViewModel>(member);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> MemberEdit(int id)
        {
            var member = await _unitOfWork.Members.GetFirstOrDefaultAsync(m => m.Id == id);
            if (member == null)
            {
                TempData["ErrorMessage"] = "Member not found.";
                return NotFound();
            }

            var model = _mapper.Map<MemberViewModel>(member);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MemberEdit(MemberViewModel model)
        {
            var member = await _unitOfWork.Members.GetFirstOrDefaultAsync(m => m.Id == model.Id);
            if (member == null)
            {
                TempData["ErrorMessage"] = "Member not found.";
                return NotFound();
            }

            // Validate Egyptian phone
            if (!Regex.IsMatch(model.Phone ?? "", @"^(010|011|012|015)\d{8}$"))
            {
                ModelState.AddModelError(nameof(model.Phone), "Phone number must be a valid 11-digit Egyptian phone number starting with 010, 011, 012, or 015.");
            }

            // Validate Email uniqueness
            var existingEmail = await _unitOfWork.Members.GetFirstOrDefaultAsync(m => m.Email == model.Email && m.Id != model.Id);
            if (existingEmail != null)
            {
                ModelState.AddModelError(nameof(model.Email), "Email is already taken by another user.");
            }

            // Validate Phone uniqueness
            var existingPhone = await _unitOfWork.Members.GetFirstOrDefaultAsync(m => m.Phone == model.Phone && m.Id != model.Id);
            if (existingPhone != null)
            {
                ModelState.AddModelError(nameof(model.Phone), "Phone is already taken by another user.");
            }

            if (!ModelState.IsValid)
            {
                model.Photo = member.Photo;
                model.Name = member.Name;
                return View(model);
            }

            member.Email = model.Email!;
            member.Phone = model.Phone!;
            member.Address.BuildingNumber = model.BuildingNumber;
            member.Address.Street = model.Street;
            member.Address.City = model.City;
            member.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Members.Update(member);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Member ID: {Id} ({Name}) updated successfully by {User}", member.Id, member.Name, User.Identity?.Name);

            TempData["SuccessMessage"] = "Member updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var member = await _unitOfWork.Members.GetFirstOrDefaultAsync(m => m.Id == id, "Memberships.Plan");
            if (member == null)
            {
                TempData["ErrorMessage"] = "Member not found.";
                return NotFound();
            }

            var model = _mapper.Map<MemberViewModel>(member);
            return View(model);
        }

        [HttpPost]
        [ActionName("DeleteConfirmed")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var member = await _unitOfWork.Members.GetFirstOrDefaultAsync(m => m.Id == id, "Bookings.Session");
            if (member == null)
            {
                TempData["ErrorMessage"] = "Member not found.";
                return NotFound();
            }

            // Business Rule: Cannot delete member with active booking (future session booking)
            var now = DateTime.Now;
            bool hasActiveBooking = member.Bookings.Any(b => b.Session != null && b.Session.StartDate > now);
            if (hasActiveBooking)
            {
                _logger.LogWarning("Deletion aborted: Member ID: {Id} ({Name}) has active future bookings.", member.Id, member.Name);
                TempData["ErrorMessage"] = "Cannot delete member with active or future session bookings!";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrEmpty(member.Photo))
            {
                DocumentSettings.DeleteFile(member.Photo, "members");
            }

            _unitOfWork.Members.Delete(member);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Member ID: {Id} ({Name}) deleted successfully by {User}", member.Id, member.Name, User.Identity?.Name);

            TempData["SuccessMessage"] = "Member deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
