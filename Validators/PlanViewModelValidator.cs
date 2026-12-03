using FluentValidation;
using GYM.ViewModels;

namespace GYM.Validators
{
    public class PlanViewModelValidator : AbstractValidator<PlanViewModel>
    {
        public PlanViewModelValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Plan Name is required")
                .MaximumLength(50).WithMessage("Name cannot exceed 50 characters");

            RuleFor(x => x.Description)
                .NotEmpty().WithMessage("Description is required")
                .MaximumLength(200).WithMessage("Description cannot exceed 200 characters");

            RuleFor(x => x.DurationDays)
                .InclusiveBetween(1, 365).WithMessage("Duration must be between 1 and 365 days");

            RuleFor(x => x.Price)
                .GreaterThan(0m).WithMessage("Price must be greater than 0");
        }
    }
}
