using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GYM.ViewModels
{
    public class MemberSessionViewModel
    {
        public int SessionId { get; set; }
        public string? CategoryName { get; set; }
        public string? Description { get; set; }
        public string? TrainerName { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int Capacity { get; set; }
        public int BookedSlots { get; set; }
        public int AvailableSlots => Math.Max(0, Capacity - BookedSlots);

        public string Status
        {
            get
            {
                var now = DateTime.Now;
                if (now < StartDate) return "Upcoming";
                if (now >= StartDate && now <= EndDate) return "Ongoing";
                return "Completed";
            }
        }

        public string DateDisplay => StartDate.ToString("MMM dd, yyyy");
        public string TimeDisplay => $"{StartDate:hh:mm tt} - {EndDate:hh:mm tt}";
        public string DurationDisplay
        {
            get
            {
                var diff = EndDate - StartDate;
                return $"{(int)diff.TotalHours:D2}:{diff.Minutes:D2}:{diff.Seconds:D2}";
            }
        }
        public string CapacityDisplay => $"{BookedSlots}/{Capacity} slots";

        public List<BookingMemberItemViewModel> Members { get; set; } = new List<BookingMemberItemViewModel>();
        public PaginatedList<BookingMemberItemViewModel>? PaginatedMembers { get; set; }
    }

    public class MemberSessionIndexViewModel
    {
        public PaginatedList<MemberSessionViewModel> UpcomingSessions { get; set; } = new();
        public PaginatedList<MemberSessionViewModel> OngoingSessions { get; set; } = new();
    }

    public class BookingMemberItemViewModel
    {
        public int MemberId { get; set; }
        public int SessionId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string MemberPhone { get; set; } = string.Empty;
        public DateTime BookingDate { get; set; }
        public bool IsAttended { get; set; }
    }

    public class CreateBookingViewModel
    {
        [Required(ErrorMessage = "Session is required")]
        public int SessionId { get; set; }

        [Required(ErrorMessage = "Member is required")]
        public int MemberId { get; set; }

        public IEnumerable<SelectListItem> AvailableMembers { get; set; } = new List<SelectListItem>();
    }
}
