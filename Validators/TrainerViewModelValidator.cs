using FluentValidation;
using GYM.ViewModels;

namespace GYM.Validators
{
    public class TrainerViewModelValidator : AbstractValidator<TrainerViewModel>
    {
        public TrainerViewModelValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Name is required")
                .MaximumLength(50).WithMessage("Name cannot exceed 50 characters");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required")
                .EmailAddress().WithMessage("Invalid email address format")
                .MaximumLength(100).WithMessage("Email cannot exceed 100 characters");

            RuleFor(x => x.Phone)
                .NotEmpty().WithMessage("Phone number is required")
                .Matches(@"^(010|011|012|015)\d{8}$")
                .WithMessage("Phone number must be a valid 11-digit Egyptian phone number starting with 010, 011, 012, or 015");

            RuleFor(x => x.DateOfBirth)
                .NotEmpty().WithMessage("Date of Birth is required")
                .LessThan(DateTime.Today).WithMessage("Date of Birth must be in the past")
                .Must(d => d.Year >= 1920).WithMessage("Date of birth cannot be earlier than 1920");

            RuleFor(x => x.Gender)
                .IsInEnum().WithMessage("Invalid gender selected");

            RuleFor(x => x.BuildingNumber)
                .GreaterThan(0).WithMessage("Building number must be greater than 0");

            RuleFor(x => x.Street)
                .NotEmpty().WithMessage("Street is required")
                .MaximumLength(30).WithMessage("Street cannot exceed 30 characters");

            RuleFor(x => x.City)
                .NotEmpty().WithMessage("City is required")
                .MaximumLength(30).WithMessage("City cannot exceed 30 characters");

            RuleFor(x => x.Specialties)
                .IsInEnum().WithMessage("Specialization is required");

            RuleFor(x => x.PhotoFile)
                .Must(file => file == null || file.Length <= 10 * 1024 * 1024)
                .WithMessage("File size exceeds the maximum allowed limit of 10MB.")
                .Must(file =>
                {
                    if (file == null) return true;
                    var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                    return ext is ".jpg" or ".jpeg" or ".png";
                })
                .WithMessage("Only (.jpg, .jpeg, .png) image files are allowed.")
                .When(x => x.PhotoFile != null);
        }
    }
}
