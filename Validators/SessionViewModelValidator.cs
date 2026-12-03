using FluentValidation;
using GYM.ViewModels;

namespace GYM.Validators
{
    public class SessionViewModelValidator : AbstractValidator<SessionViewModel>
    {
        public SessionViewModelValidator()
        {
            RuleFor(x => x.CategoryId)
                .GreaterThan(0).WithMessage("Category is required");

            RuleFor(x => x.TrainerId)
                .GreaterThan(0).WithMessage("Trainer is required");

            RuleFor(x => x.Description)
                .NotEmpty().WithMessage("Description is required")
                .MaximumLength(500).WithMessage("Description cannot exceed 500 characters");

            RuleFor(x => x.Capacity)
                .InclusiveBetween(1, 25).WithMessage("Capacity must be between 1 and 25");

            RuleFor(x => x.StartDate)
                .NotEmpty().WithMessage("Start Date & Time is required");

            RuleFor(x => x.EndDate)
                .NotEmpty().WithMessage("End Date & Time is required")
                .GreaterThan(x => x.StartDate).WithMessage("End Date & Time must be after Start Date & Time");
        }
    }

    public class UpdateSessionViewModelValidator : AbstractValidator<UpdateSessionViewModel>
    {
        public UpdateSessionViewModelValidator()
        {
            RuleFor(x => x.TrainerId)
                .GreaterThan(0).WithMessage("Trainer is required");

            RuleFor(x => x.Description)
                .NotEmpty().WithMessage("Description is required")
                .MaximumLength(500).WithMessage("Description cannot exceed 500 characters");

            RuleFor(x => x.StartDate)
                .NotEmpty().WithMessage("Start Date & Time is required");

            RuleFor(x => x.EndDate)
                .NotEmpty().WithMessage("End Date & Time is required")
                .GreaterThan(x => x.StartDate).WithMessage("End Date & Time must be after Start Date & Time");
        }
    }
}
