using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace GYM.Attributes
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public class MaxFileSizeAttribute : ValidationAttribute
    {
        private readonly int _maxFileSizeInBytes;

        public MaxFileSizeAttribute(int maxFileSizeInBytes)
        {
            _maxFileSizeInBytes = maxFileSizeInBytes;
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is IFormFile file)
            {
                if (file.Length > _maxFileSizeInBytes)
                {
                    var maxMb = _maxFileSizeInBytes / (1024.0 * 1024.0);
                    return new ValidationResult(
                        ErrorMessage ?? $"Maximum allowed file size is {maxMb:0.##} MB.");
                }
            }

            return ValidationResult.Success;
        }
    }
}
