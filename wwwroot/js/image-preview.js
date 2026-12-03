/**
 * Image Preview and Client-Side Validation Module
 * Handles instant image preview and preliminary file size & format validation.
 */
document.addEventListener("DOMContentLoaded", function () {
    initImagePreview();
});

function initImagePreview() {
    const imageInput = document.getElementById("trainerImageInput") || document.querySelector("[data-image-input]");
    const imagePreview = document.getElementById("imagePreview") || document.querySelector("[data-image-preview]");
    const clientError = document.getElementById("imageClientError") || document.querySelector("[data-image-error]");

    if (!imageInput || !imagePreview) {
        return;
    }

    const defaultSrc = imagePreview.getAttribute("data-default-src") || imagePreview.src;
    const maxSizeBytes = 2 * 1024 * 1024; // 2MB
    const allowedExtensions = [".jpg", ".jpeg", ".png"];

    imageInput.addEventListener("change", function () {
        const file = this.files && this.files[0];

        if (!file) {
            imagePreview.src = defaultSrc;
            if (clientError) {
                clientError.textContent = "";
                clientError.style.display = "none";
            }
            return;
        }

        // 1. Client-Side Size Validation (Max: 2MB)
        if (file.size > maxSizeBytes) {
            if (clientError) {
                clientError.textContent = "File size exceeds 2MB! Please select an image under 2MB.";
                clientError.style.display = "block";
            }
            this.value = ""; // Reset file input
            imagePreview.src = defaultSrc; // Revert preview to original/default
            return;
        }

        // 2. Client-Side Format/Extension Validation (.jpg, .jpeg, .png)
        const fileName = file.name.toLowerCase();
        const isValidExtension = allowedExtensions.some(ext => fileName.endsWith(ext));

        if (!isValidExtension) {
            if (clientError) {
                clientError.textContent = "Invalid format! Only .jpg, .jpeg, and .png images are allowed.";
                clientError.style.display = "block";
            }
            this.value = "";
            imagePreview.src = defaultSrc;
            return;
        }

        // Validation passed: clear errors
        if (clientError) {
            clientError.textContent = "";
            clientError.style.display = "none";
        }

        // 3. Display preview immediately via FileReader
        const reader = new FileReader();
        reader.onload = function (e) {
            imagePreview.src = e.target.result;
        };
        reader.readAsDataURL(file);
    });
}
