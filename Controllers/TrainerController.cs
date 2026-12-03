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
    public class TrainerController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<TrainerController> _logger;

        public TrainerController(IUnitOfWork unitOfWork, IMapper mapper, ILogger<TrainerController> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<IActionResult> Index(
            string? searchTerm = null,
            string? specialty = null,
            string? gender = null,
            string? sortBy = "newest",
            int pageNumber = 1,
            int pageSize = 6)
        {
            var trainers = await _unitOfWork.Trainers.GetAllAsync();
            var viewModels = _mapper.Map<IEnumerable<TrainerViewModel>>(trainers).AsQueryable();

            // 1. Search by Name, Email, or Phone
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLower();
                viewModels = viewModels.Where(t =>
                    (!string.IsNullOrEmpty(t.Name) && t.Name.ToLower().Contains(term)) ||
                    (!string.IsNullOrEmpty(t.Email) && t.Email.ToLower().Contains(term)) ||
                    (!string.IsNullOrEmpty(t.Phone) && t.Phone.Contains(term)));
            }

            // 2. Filter by Specialty
            if (!string.IsNullOrWhiteSpace(specialty) && Enum.TryParse<Specialties>(specialty, true, out var parsedSpecialty))
            {
                viewModels = viewModels.Where(t => t.Specialties == parsedSpecialty);
            }

            // 3. Filter by Gender
            if (!string.IsNullOrWhiteSpace(gender) && Enum.TryParse<Gender>(gender, true, out var parsedGender))
            {
                viewModels = viewModels.Where(t => t.Gender == parsedGender);
            }

            // 4. Sort
            viewModels = sortBy?.ToLower() switch
            {
                "name_asc" => viewModels.OrderBy(t => t.Name),
                "name_desc" => viewModels.OrderByDescending(t => t.Name),
                "specialty" => viewModels.OrderBy(t => t.Specialties.ToString()),
                "oldest" => viewModels.OrderBy(t => t.HireDate),
                _ => viewModels.OrderByDescending(t => t.HireDate)
            };

            var model = PaginatedList<TrainerViewModel>.Create(viewModels, pageNumber, pageSize);

            ViewBag.SearchTerm = searchTerm;
            ViewBag.Specialty = specialty;
            ViewBag.Gender = gender;
            ViewBag.SortBy = sortBy ?? "newest";

            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new TrainerViewModel
            {
                DateOfBirth = new DateTime(2000, 1, 1)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTrainer(TrainerViewModel model)
        {
            // Validate Egyptian phone
            if (!Regex.IsMatch(model.Phone ?? "", @"^(010|011|012|015)\d{8}$"))
            {
                ModelState.AddModelError(nameof(model.Phone), "Phone number must be a valid 11-digit Egyptian phone number starting with 010, 011, 012, or 015.");
            }

            // Validate Unique Email
            var existingEmail = await _unitOfWork.Trainers.GetFirstOrDefaultAsync(t => t.Email == model.Email);
            if (existingEmail != null)
            {
                ModelState.AddModelError(nameof(model.Email), "A trainer with this email already exists.");
            }

            // Validate Unique Phone
            var existingPhone = await _unitOfWork.Trainers.GetFirstOrDefaultAsync(t => t.Phone == model.Phone);
            if (existingPhone != null)
            {
                ModelState.AddModelError(nameof(model.Phone), "A trainer with this phone number already exists.");
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Trainer failed to create. Please check the entered data.";
                return View("Create", model);
            }

            if (model.PhotoFile != null && model.PhotoFile.Length > 0)
            {
                try
                {
                    model.Photo = DocumentSettings.UploadFile(model.PhotoFile, "trainers");
                }
                catch (ArgumentException ex)
                {
                    ModelState.AddModelError(nameof(model.PhotoFile), ex.Message);
                    TempData["ErrorMessage"] = ex.Message;
                    return View("Create", model);
                }
                catch (Exception)
                {
                    ModelState.AddModelError(nameof(model.PhotoFile), "Failed to upload photo. Please try again.");
                    TempData["ErrorMessage"] = "Failed to upload photo.";
                    return View("Create", model);
                }
            }

            var trainer = _mapper.Map<Trainer>(model);
            trainer.HireDate = DateTime.UtcNow;
            trainer.CreatedAt = DateTime.UtcNow;

            await _unitOfWork.Trainers.AddAsync(trainer);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Trainer {Name} (ID: {Id}) created successfully with specialization {Specialties} by {User}",
                trainer.Name, trainer.Id, trainer.Specialties, User.Identity?.Name);

            TempData["SuccessMessage"] = "Trainer created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var trainer = await _unitOfWork.Trainers.GetFirstOrDefaultAsync(t => t.Id == id);
            if (trainer == null)
            {
                TempData["ErrorMessage"] = "Trainer not found.";
                return NotFound();
            }

            var model = _mapper.Map<TrainerViewModel>(trainer);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var trainer = await _unitOfWork.Trainers.GetFirstOrDefaultAsync(t => t.Id == id);
            if (trainer == null)
            {
                TempData["ErrorMessage"] = "Trainer not found.";
                return NotFound();
            }

            var model = _mapper.Map<TrainerViewModel>(trainer);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(TrainerViewModel model)
        {
            var trainer = await _unitOfWork.Trainers.GetFirstOrDefaultAsync(t => t.Id == model.Id);
            if (trainer == null)
            {
                TempData["ErrorMessage"] = "Trainer not found.";
                return NotFound();
            }

            // Validate Egyptian phone
            if (!Regex.IsMatch(model.Phone ?? "", @"^(010|011|012|015)\d{8}$"))
            {
                ModelState.AddModelError(nameof(model.Phone), "Phone number must be a valid 11-digit Egyptian phone number starting with 010, 011, 012, or 015.");
            }

            // Validate Email uniqueness
            var existingEmail = await _unitOfWork.Trainers.GetFirstOrDefaultAsync(t => t.Email == model.Email && t.Id != model.Id);
            if (existingEmail != null)
            {
                ModelState.AddModelError(nameof(model.Email), "Email is already taken by another user.");
            }

            // Validate Phone uniqueness
            var existingPhone = await _unitOfWork.Trainers.GetFirstOrDefaultAsync(t => t.Phone == model.Phone && t.Id != model.Id);
            if (existingPhone != null)
            {
                ModelState.AddModelError(nameof(model.Phone), "Phone is already taken by another user.");
            }

            if (!ModelState.IsValid)
            {
                model.Name = trainer.Name;
                return View(model);
            }

            trainer.Email = model.Email!;
            trainer.Phone = model.Phone!;
            trainer.Address.BuildingNumber = model.BuildingNumber;
            trainer.Address.Street = model.Street;
            trainer.Address.City = model.City;
            trainer.Specialties = model.Specialties;
            trainer.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Trainers.Update(trainer);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Trainer ID {Id} ({Name}) updated successfully by {User}", trainer.Id, trainer.Name, User.Identity?.Name);

            TempData["SuccessMessage"] = "Trainer updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var trainer = await _unitOfWork.Trainers.GetFirstOrDefaultAsync(t => t.Id == id);
            if (trainer == null)
            {
                TempData["ErrorMessage"] = "Trainer not found.";
                return NotFound();
            }

            var model = _mapper.Map<TrainerViewModel>(trainer);
            return View(model);
        }

        [HttpPost]
        [ActionName("DeleteConfirmed")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var trainer = await _unitOfWork.Trainers.GetFirstOrDefaultAsync(t => t.Id == id, "Sessions");
            if (trainer == null)
            {
                TempData["ErrorMessage"] = "Trainer not found.";
                return NotFound();
            }

            // Business Rule: Cannot delete trainer with future sessions
            var now = DateTime.Now;
            bool hasFutureSessions = trainer.Sessions.Any(s => s.StartDate > now);
            if (hasFutureSessions)
            {
                _logger.LogWarning("Deletion aborted: Trainer ID {Id} ({Name}) has scheduled future sessions.", trainer.Id, trainer.Name);
                TempData["ErrorMessage"] = "Cannot delete trainer who has scheduled future sessions!";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrEmpty(trainer.Photo))
            {
                DocumentSettings.DeleteFile(trainer.Photo, "trainers");
            }

            _unitOfWork.Trainers.Delete(trainer);
            await _unitOfWork.CompleteAsync();

            _logger.LogInformation("Trainer ID {Id} ({Name}) deleted successfully by {User}", trainer.Id, trainer.Name, User.Identity?.Name);

            TempData["SuccessMessage"] = "Trainer deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
