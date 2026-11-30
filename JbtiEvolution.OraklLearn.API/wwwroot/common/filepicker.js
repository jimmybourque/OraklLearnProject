
// ----------------------------------------------------------
// Pick a local file and return a base64 data URL (no object URLs).
// ----------------------------------------------------------
function pickLocalFileUrl({ accept = '' } = {}) {

    // Prefer File System Access API when available
    if (window.showOpenFilePicker) {

        return (async () => {

            const pickerOpts = {
                multiple: false,
                // Omitting 'types' to keep it generic and avoid complex accept mapping.
                // You can still restrict types by validating the returned file later.
            };

            const [handle] = await window.showOpenFilePicker(pickerOpts);
            const file = await handle.getFile();

            const dataUrl = await readBlobAsDataURL(file);
            const base64 = extractBase64(dataUrl);
            const mimeType = file.type || dataUrl.slice(dataUrl.indexOf(':') + 1, dataUrl.indexOf(';'));

            return {
                url: dataUrl, // alias for convenience
                dataUrl,
                base64,
                file,
                name: file.name,
                size: file.size,
                lastModified: file.lastModified,
                mimeType
            };
        })();
    }

    // Fallback using a hidden <input type="file">
    return new Promise((resolve, reject) => {

        const input = document.createElement('input');
        input.type = 'file';
        input.accept = accept; // e.g. "image/*,.pdf"
        input.style.position = 'fixed';
        input.style.left = '-9999px';
        document.body.appendChild(input);

        const cleanup = () => {
            try { document.body.removeChild(input); } catch { }
        };

        const onChange = async () => {

            const file = input.files && input.files[0];
            cleanup();

            if (!file) {
                reject(new Error('No file selected'));
                return;
            }

            try {
                const dataUrl = await readBlobAsDataURL(file);
                const base64 = extractBase64(dataUrl);
                const mimeType = file.type || dataUrl.slice(dataUrl.indexOf(':') + 1, dataUrl.indexOf(';'));

                resolve({
                    url: dataUrl, // alias for convenience
                    dataUrl,
                    base64,
                    file,
                    name: file.name,
                    size: file.size,
                    lastModified: file.lastModified,
                    mimeType
                });

            } catch (err) {
                reject(err);
            }
        };

        input.addEventListener('change', onChange, { once: true });

        // If the user cancels, some browsers won't fire 'change'.
        // Best-effort guard to reject if nothing happens for 30s.
        const cancelGuard = setTimeout(() => {

            if (document.body.contains(input) && (!input.files || input.files.length === 0)) {
                cleanup();
                reject(new Error('File selection was canceled'));
            }
        }, 30000);

        input.addEventListener('click', () => clearTimeout(cancelGuard), { once: true });

        input.click();
    });
}


// ----------------------------------------------------------
// Downloads an image, validates/decodes it, resizes so BOTH 
// width and height are <= maxSize (no upscaling), and returns 
// a base64 data URL(no blob / object URLs).
// ----------------------------------------------------------
async function downloadAndResizeImage(imageUrl, {
    maxSize = 700,      // both width and height will be <= maxSize
    format = 'auto',    // 'auto' or explicit mime: 'image/png','image/jpeg','image/webp', etc.
    quality = 0.92      // for lossy formats like JPEG/WebP
} = {}) {

    // 1) Fetch the file
    const res = await fetch(imageUrl, { mode: 'cors' });

    if (!res.ok)
        throw new Error(`Failed to fetch: ${res.status} ${res.statusText}`);

    const contentType = (res.headers.get('Content-Type') || '').toLowerCase();
    const blob = await res.blob();

    // 2) Validate/Decode to get dimensions
    const imgData = await decodeImageFromBlob(blob); // throws if not decodable
    const { width, height, imageBitmap, imageEl } = imgData;

    // 3) Compute scale so both dimensions are <= maxSize (do not upscale)
    const scale = Math.min(maxSize / width, maxSize / height, 1);
    const targetWidth = Math.max(1, Math.round(width * scale));
    const targetHeight = Math.max(1, Math.round(height * scale));

    // 4) Draw to canvas at new size
    const canvas = document.createElement('canvas');
    canvas.width = targetWidth;
    canvas.height = targetHeight;
    const ctx = canvas.getContext('2d', { alpha: true });
    ctx.imageSmoothingEnabled = true;
    ctx.imageSmoothingQuality = 'high';

    if (imageBitmap) {
        ctx.drawImage(imageBitmap, 0, 0, targetWidth, targetHeight);
        imageBitmap.close?.();
    } else {
        ctx.drawImage(imageEl, 0, 0, targetWidth, targetHeight);
    }

    // 5) Decide output type and get base64 data URL
    let outType = resolveOutputType(format, contentType);
    let dataUrl = canvas.toDataURL(outType, normalizeQuality(outType, quality));

    // If something went wrong, fall back to PNG
    if (typeof dataUrl !== 'string' || !dataUrl.startsWith('data:image/')) {
        outType = 'image/png';
        dataUrl = canvas.toDataURL(outType, 1);
    }

    const base64 = extractBase64(dataUrl);

    return {
        url: dataUrl, // alias for convenience
        dataUrl,
        base64,
        type: outType,
        width: targetWidth,
        height: targetHeight
    };
}


// ----------------------------------------------------------
// Helper: decode image from blob using createImageBitmap 
// if available, else HTMLImageElement via base64 data URL
// ----------------------------------------------------------
async function decodeImageFromBlob(blob) {

    if ('createImageBitmap' in window) {

        try {

            const bitmap = await createImageBitmap(blob);
            return { width: bitmap.width, height: bitmap.height, imageBitmap: bitmap };

        } catch {
            // Fall through to base64+Image fallback
        }
    }

    const dataUrl = await readBlobAsDataURL(blob);
    const img = await loadImageFromDataURL(dataUrl);

    return { width: img.naturalWidth, height: img.naturalHeight, imageEl: img };
}


// ----------------------------------------------------------
// Helper: read Blob/File as base64 data URL
// ----------------------------------------------------------
function readBlobAsDataURL(blob) {

    return new Promise((resolve, reject) => {
        const fr = new FileReader();
        fr.onload = () => resolve(fr.result);
        fr.onerror = () => reject(fr.error || new Error('Failed to read file as data URL'));
        fr.readAsDataURL(blob);
    });
}


// ----------------------------------------------------------
// Helper: load image element from data URL
// ----------------------------------------------------------
function loadImageFromDataURL(dataUrl) {

    return new Promise((resolve, reject) => {

        const img = new Image();

        // data URLs are same-origin by definition; crossOrigin not required
        img.onload = () => {
            if ('decode' in img) {
                img.decode().then(() => resolve(img)).catch(() => resolve(img));
            } else {
                resolve(img);
            }
        };

        img.onerror = () => reject(new Error('Image failed to load.'));
        img.src = dataUrl;
    });
}


// ----------------------------------------------------------
// Helper: choose output type
// ----------------------------------------------------------
function resolveOutputType(format, originalType) {

    if (format && format !== 'auto')
        return format;

    return /^image\//.test(originalType) ? originalType : 'image/png';
}

// ----------------------------------------------------------
// Helper: data URL base64 extractor
// ----------------------------------------------------------
function extractBase64(dataUrl) {

    const comma = dataUrl.indexOf(',');
    return comma >= 0 ? dataUrl.slice(comma + 1) : '';
}


// ----------------------------------------------------------
// Helper: ensure quality only applies to lossy formats
// ----------------------------------------------------------
function normalizeQuality(type, quality) {

    const lossy = /^(image\/jpeg|image\/webp|image\/avif)$/i.test(type);

    if (!lossy)
        return 1;

    const q = Number.isFinite(quality) ? quality : 0.92;

    return Math.min(1, Math.max(0, q));
}


// ----------------------------------------------------------
// Create a blank image with border and a X.
// ----------------------------------------------------------
function createBase64XImageURL() {

    const width = 175;
    const height = 100;

    const canvas = document.createElement('canvas');
    canvas.width = width;
    canvas.height = height;

    const ctx = canvas.getContext('2d');

    // Optional background (transparent by default)
    // ctx.fillStyle = '#ffffff';
    // ctx.fillRect(0, 0, width, height);

    ctx.strokeStyle = 'gray';
    ctx.lineWidth = 0.75;
    ctx.lineCap = 'butt';

    // Half-pixel alignment for crisp 1px lines
    const o = 0.5;

    // 1px red border
    ctx.strokeRect(o, o, width - 1, height - 1);

    // Diagonal lines (X)
    ctx.beginPath();
    ctx.moveTo(o, o);
    ctx.lineTo(width - o, height - o);
    ctx.moveTo(width - o, o);
    ctx.lineTo(o, height - o);
    ctx.stroke();

    // Return base64 data URL
    return canvas.toDataURL('image/png');
}


// ----------------------------------------------------------
// Validates the client-side file metadata before image decoding.
// The server remains authoritative and validates the binary signature.
// ----------------------------------------------------------
function isSupportedImageFile(fileInfo) {

    const supportedMimeTypes = [
        'image/jpeg',
        'image/png',
        'image/gif',
        'image/bmp',
        'image/webp'
    ];
    const supportedExtensions = ['.jpg', '.jpeg', '.png', '.gif', '.bmp', '.webp'];

    const mimeType = (fileInfo?.mimeType || '').toLowerCase().split(';', 1)[0];
    const fileName = (fileInfo?.name || '').toLowerCase();

    return supportedMimeTypes.includes(mimeType) ||
        supportedExtensions.some(extension => fileName.endsWith(extension));
}
