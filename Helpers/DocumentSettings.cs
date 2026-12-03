using Microsoft.AspNetCore.Http;

namespace GYM.Helpers
{
    public static class DocumentSettings
    {
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png" };
        private const long MaxFileSizeInBytes = 10 * 1024 * 1024; // 10 MB

        /// <summary>
        /// Validates the uploaded file defensively against null/empty, size limit, and allowed extensions.
        /// </summary>
        private static void ValidateImageFile(IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                throw new ArgumentException("No file was uploaded or the uploaded file is empty.", nameof(file));
            }

            // Defensive check: File size limit (2MB)
            if (file.Length > MaxFileSizeInBytes)
            {
                throw new ArgumentException(
                    $"File size exceeds the maximum allowed limit of {MaxFileSizeInBytes / (1024 * 1024)}MB.",
                    nameof(file));
            }

            // Defensive check: Allowed image extension (.jpg, .jpeg, .png)
            var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
            if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
            {
                throw new ArgumentException(
                    $"Invalid file extension '{extension}'. Only ({string.Join(", ", AllowedExtensions)}) are allowed.",
                    nameof(file));
            }

            // Defensive check: Content-Type
            if (!string.IsNullOrEmpty(file.ContentType) &&
                !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("The uploaded file must be a valid image.", nameof(file));
            }
        }

        private static string ResolveFolderPath(string folderName)
        {
            string folderPath;
            if (string.IsNullOrWhiteSpace(folderName) || folderName.Equals("images", StringComparison.OrdinalIgnoreCase))
            {
                folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
            }
            else if (folderName.StartsWith("images/", StringComparison.OrdinalIgnoreCase) || folderName.StartsWith("images\\", StringComparison.OrdinalIgnoreCase))
            {
                folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", folderName);
            }
            else
            {
                folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", folderName);
            }

            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            return folderPath;
        }

        public static string UploadFile(IFormFile? file, string folderName = "")
        {
            if (file == null || file.Length == 0)
            {
                return string.Empty;
            }

            // Perform defensive validations
            ValidateImageFile(file);

            // Determine target folder path inside wwwroot/images
            string folderPath = ResolveFolderPath(folderName);

            // Generate unique and safe file name
            string safeFileName = Path.GetFileName(file.FileName);
            string extension = Path.GetExtension(safeFileName).ToLowerInvariant();
            string fileName = $"{Guid.NewGuid()}_{Path.GetFileNameWithoutExtension(safeFileName)}{extension}";
            string filePath = Path.Combine(folderPath, fileName);

            using var fileStream = new FileStream(filePath, FileMode.Create);
            file.CopyTo(fileStream);

            return fileName;
        }

        public static async Task<string> UploadFileAsync(IFormFile? file, string folderName = "")
        {
            if (file == null || file.Length == 0)
            {
                return string.Empty;
            }

            // Perform defensive validations
            ValidateImageFile(file);

            // Determine target folder path inside wwwroot/images
            string folderPath = ResolveFolderPath(folderName);

            // Generate unique and safe file name
            string safeFileName = Path.GetFileName(file.FileName);
            string extension = Path.GetExtension(safeFileName).ToLowerInvariant();
            string fileName = $"{Guid.NewGuid()}_{Path.GetFileNameWithoutExtension(safeFileName)}{extension}";
            string filePath = Path.Combine(folderPath, fileName);

            using var fileStream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(fileStream);

            return fileName;
        }

        public static bool DeleteFile(string fileName, string folderName = "")
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return false;
            }

            string folderPath = ResolveFolderPath(folderName);
            string safeFileName = Path.GetFileName(fileName);
            string filePath = Path.Combine(folderPath, safeFileName);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                return true;
            }

            return false;
        }
    }
}
