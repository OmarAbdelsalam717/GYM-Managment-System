using System.ComponentModel.DataAnnotations;
using GYM.Attributes;
using GYM.DAL.Models.Enums;
using Microsoft.AspNetCore.Http;

namespace GYM.ViewModels
{
    public class MemberViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Name is required")]
        [StringLength(50, ErrorMessage = "Name cannot exceed 50 characters")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address format")]
        [StringLength(100, ErrorMessage = "Email cannot exceed 100 characters")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required")]
        [RegularExpression(@"^(010|011|012|015)\d{8}$", ErrorMessage = "Phone number must be a valid 11-digit Egyptian phone number starting with 010, 011, 012, or 015")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Date of Birth is required")]
        [DataType(DataType.Date)]
        public DateTime DateOfBirth { get; set; } = new DateTime(2000, 1, 1);

        [Required(ErrorMessage = "Gender is required")]
        public Gender Gender { get; set; }

        public string? Photo { get; set; }

        [AllowedExtensions(".jpg", ".jpeg", ".png", ErrorMessage = "Only (.jpg, .jpeg, .png) image files are allowed.")]
        [MaxFileSize(10 * 1024 * 1024, ErrorMessage = "File size exceeds the maximum allowed limit of 10MB.")]
        public IFormFile? PhotoFile { get; set; }

        public DateTime JoinDate { get; set; } = DateTime.UtcNow;

        // Address
        [Required(ErrorMessage = "Building Number is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Building number must be greater than 0")]
        public int BuildingNumber { get; set; }

        [Required(ErrorMessage = "Street is required")]
        [StringLength(30, ErrorMessage = "Street cannot exceed 30 characters")]
        public string Street { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required")]
        [StringLength(30, ErrorMessage = "City cannot exceed 30 characters")]
        public string City { get; set; } = string.Empty;

        // Health Record
        [Required(ErrorMessage = "Height is required")]
        [Range(50, 300, ErrorMessage = "Height must be between 50 and 300 cm")]
        public decimal Height { get; set; }

        [Required(ErrorMessage = "Weight is required")]
        [Range(20, 500, ErrorMessage = "Weight must be between 20 and 500 kg")]
        public decimal Weight { get; set; }

        [Required(ErrorMessage = "Blood type is required")]
        [StringLength(5, ErrorMessage = "Invalid blood type")]
        public string BloodType { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Note cannot exceed 500 characters")]
        public string? Note { get; set; }

        // Extra details for display
        public string? ActivePlanName { get; set; }
    }
}
