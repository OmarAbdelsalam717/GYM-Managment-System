/**
 * Advanced Image Cropper & Adjustment Module
 * Supports up to 10MB images with real-time interactive cropping, zoom, rotate, and circular preview.
 */
function setupImageCropper(options) {
    const inputId = options.inputId || 'photoInput';
    const previewId = options.previewId || 'photoPreview';
    const errorId = options.errorId || 'photoClientError';
    const modalId = options.modalId || 'imageCropModal';

    const fileInput = document.getElementById(inputId);
    const photoPreview = document.getElementById(previewId);
    const clientError = document.getElementById(errorId);
    const cropModalEl = document.getElementById(modalId);
    const cropperImage = document.getElementById('cropperImage');
    const btnApplyCrop = document.getElementById('btnApplyCrop');
    const btnCancelCrop = document.getElementById('btnCancelCrop');
    const cropModalCloseBtn = document.getElementById('cropModalCloseBtn');

    if (!fileInput || !photoPreview || !cropModalEl || !cropperImage) {
        return;
    }

    const maxSizeBytes = 10 * 1024 * 1024; // 10MB
    const allowedExtensions = ['.jpg', '.jpeg', '.png'];
    let cropper = null;
    let originalFile = null;
    const cropModal = new bootstrap.Modal(cropModalEl);

    // File selection handler
    fileInput.addEventListener('change', function (e) {
        const file = this.files && this.files[0];
        if (!file) {
            return;
        }

        // 1. File Size Validation (Max: 10MB)
        if (file.size > maxSizeBytes) {
            showError('File size exceeds the maximum allowed limit of 10MB! Please choose a smaller image.');
            this.value = '';
            return;
        }

        // 2. Extension Validation
        const fileName = file.name.toLowerCase();
        const isValid = allowedExtensions.some(ext => fileName.endsWith(ext));
        if (!isValid) {
            showError('Invalid file type! Only (.jpg, .jpeg, .png) image formats are allowed.');
            this.value = '';
            return;
        }

        hideError();
        originalFile = file;

        // Load image into cropper modal
        const reader = new FileReader();
        reader.onload = function (event) {
            cropperImage.src = event.target.result;
            cropModal.show();
        };
        reader.readAsDataURL(file);
    });

    // When modal opens, initialize Cropper
    cropModalEl.addEventListener('shown.bs.modal', function () {
        if (typeof Cropper === 'undefined') {
            console.error('Cropper.js library is not loaded.');
            return;
        }

        if (cropper) {
            cropper.destroy();
        }

        cropper = new Cropper(cropperImage, {
            aspectRatio: 1, // 1:1 square/circular avatar crop
            viewMode: 1,
            dragMode: 'move',
            autoCropArea: 0.9,
            restore: false,
            guides: true,
            center: true,
            highlight: false,
            cropBoxMovable: true,
            cropBoxResizable: true,
            toggleDragModeOnDblclick: false,
            preview: '.img-preview'
        });
    });

    // Clean up cropper when modal closes
    cropModalEl.addEventListener('hidden.bs.modal', function () {
        if (cropper) {
            cropper.destroy();
            cropper = null;
        }
    });

    // Toolbar button handlers
    const btnZoomIn = document.getElementById('btnZoomIn');
    if (btnZoomIn) {
        btnZoomIn.onclick = () => { if (cropper) cropper.zoom(0.1); };
    }

    const btnZoomOut = document.getElementById('btnZoomOut');
    if (btnZoomOut) {
        btnZoomOut.onclick = () => { if (cropper) cropper.zoom(-0.1); };
    }

    const btnRotateLeft = document.getElementById('btnRotateLeft');
    if (btnRotateLeft) {
        btnRotateLeft.onclick = () => { if (cropper) cropper.rotate(-90); };
    }

    const btnRotateRight = document.getElementById('btnRotateRight');
    if (btnRotateRight) {
        btnRotateRight.onclick = () => { if (cropper) cropper.rotate(90); };
    }

    const btnResetCrop = document.getElementById('btnResetCrop');
    if (btnResetCrop) {
        btnResetCrop.onclick = () => { if (cropper) cropper.reset(); };
    }

    // Apply crop button
    if (btnApplyCrop) {
        btnApplyCrop.onclick = function () {
            if (!cropper) return;

            const canvas = cropper.getCroppedCanvas({
                width: 500,
                height: 500,
                imageSmoothingEnabled: true,
                imageSmoothingQuality: 'high'
            });

            if (!canvas) return;

            // 1. Update Preview Image on the form
            photoPreview.src = canvas.toDataURL('image/jpeg', 0.92);

            // 2. Convert Canvas to Blob and assign to FileInput via DataTransfer
            canvas.toBlob(function (blob) {
                if (blob && originalFile) {
                    const fileName = originalFile.name.replace(/\.[^/.]+$/, "") + "_cropped.jpg";
                    const croppedFile = new File([blob], fileName, { type: 'image/jpeg', lastModified: Date.now() });

                    try {
                        const dataTransfer = new DataTransfer();
                        dataTransfer.items.add(croppedFile);
                        fileInput.files = dataTransfer.files;
                    } catch (err) {
                        console.warn('DataTransfer not supported, raw file remains in input:', err);
                    }
                }
                cropModal.hide();
            }, 'image/jpeg', 0.92);
        };
    }

    function showError(msg) {
        if (clientError) {
            clientError.textContent = msg;
            clientError.style.display = 'block';
        } else {
            alert(msg);
        }
    }

    function hideError() {
        if (clientError) {
            clientError.textContent = '';
            clientError.style.display = 'none';
        }
    }
}
