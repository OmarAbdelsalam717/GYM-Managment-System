using System.ComponentModel.DataAnnotations;
using GYM.Attributes;
using GYM.DAL.Models.Enums;
using Microsoft.AspNetCore.Http;

namespace GYM.ViewModels
{
    public class TrainerViewModel
    {
        public int Id { get; set; }

        public string? Photo { get; set; }

        [AllowedExtensions(".jpg", ".jpeg", ".png", ErrorMessage = "Only (.jpg, .jpeg, .png) image files are allowed.")]
        [MaxFileSize(10 * 1024 * 1024, ErrorMessage = "File size exceeds the maximum allowed limit of 10MB.")]
        public IFormFile? PhotoFile { get; set; }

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

        [Required(ErrorMessage = "Building Number is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Building number must be greater than 0")]
        public int BuildingNumber { get; set; }

        [Required(ErrorMessage = "Street is required")]
        [StringLength(30, ErrorMessage = "Street cannot exceed 30 characters")]
        public string Street { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required")]
        [StringLength(30, ErrorMessage = "City cannot exceed 30 characters")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "Specialization is required")]
        public Specialties Specialties { get; set; }

        public DateTime HireDate { get; set; } = DateTime.UtcNow;
    }
}
