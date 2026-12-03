using FluentValidation;
using GYM.ViewModels;

namespace GYM.Validators
{
    public class MembershipViewModelValidator : AbstractValidator<MembershipViewModel>
    {
        public MembershipViewModelValidator()
        {
            RuleFor(x => x.MemberId)
                .GreaterThan(0).WithMessage("Member is required");

            RuleFor(x => x.PlanId)
                .GreaterThan(0).WithMessage("Plan is required");
        }
    }

    public class CreateBookingViewModelValidator : AbstractValidator<CreateBookingViewModel>
    {
        public CreateBookingViewModelValidator()
        {
            RuleFor(x => x.SessionId)
                .GreaterThan(0).WithMessage("Session is required");

            RuleFor(x => x.MemberId)
                .GreaterThan(0).WithMessage("Member is required");
        }
    }
}
