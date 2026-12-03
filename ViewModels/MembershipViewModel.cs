using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GYM.ViewModels
{
    public class MembershipViewModel
    {
        [Required(ErrorMessage = "Member is required")]
        public int MemberId { get; set; }
        public string? MemberName { get; set; }

        [Required(ErrorMessage = "Plan is required")]
        public int PlanId { get; set; }
        public string? PlanName { get; set; }

        [Required(ErrorMessage = "Start Date is required")]
        [DataType(DataType.Date)]
        [Display(Name = "Membership Start Date")]
        public DateTime StartDate { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Membership End Date")]
        public DateTime EndDate { get; set; }

        public string Status
        {
            get
            {
                var now = DateTime.Now;
                if (StartDate > now) return "Upcoming";
                if (EndDate > now) return "Active";
                return "Expired";
            }
        }

        public IEnumerable<SelectListItem> AvailableMembers { get; set; } = new List<SelectListItem>();
        public IEnumerable<SelectListItem> AvailablePlans { get; set; } = new List<SelectListItem>();
    }
}
