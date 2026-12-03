using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GYM.ViewModels
{
    public class SessionViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Category is required")]
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }

        [Required(ErrorMessage = "Trainer is required")]
        public int TrainerId { get; set; }
        public string? TrainerName { get; set; }

        [Required(ErrorMessage = "Description is required")]
        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Capacity is required")]
        [Range(1, 25, ErrorMessage = "Capacity must be between 1 and 25")]
        public int Capacity { get; set; }

        [Required(ErrorMessage = "Start Date & Time is required")]
        public DateTime StartDate { get; set; } = DateTime.Now.AddDays(1);

        [Required(ErrorMessage = "End Date & Time is required")]
        public DateTime EndDate { get; set; } = DateTime.Now.AddDays(1).AddHours(1);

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

        public IEnumerable<SelectListItem> AvailableCategories { get; set; } = new List<SelectListItem>();
        public IEnumerable<SelectListItem> AvailableTrainers { get; set; } = new List<SelectListItem>();
    }

    public class UpdateSessionViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Trainer is required")]
        public int TrainerId { get; set; }
        public string? TrainerName { get; set; }

        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }

        [Required(ErrorMessage = "Description is required")]
        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Start Date & Time is required")]
        public DateTime StartDate { get; set; }

        [Required(ErrorMessage = "End Date & Time is required")]
        public DateTime EndDate { get; set; }

        public IEnumerable<SelectListItem> AvailableTrainers { get; set; } = new List<SelectListItem>();
    }
}
