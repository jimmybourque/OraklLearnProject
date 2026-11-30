// ----------------------------------------------------------
// Load the user's collection.
// ----------------------------------------------------------
async function loadCollection() {

    try {
        var response = await fetch('/collection/books', {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.ok) {
            collection = await response.json();
            return true;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationsbr.hasOwnProperty(`httpError${response.status}`)) {
            console.error(`httpError${response.status}`);
            return false;
        } else {
            console.error(`httpError${response.status}`);
            return false;
        }
    }
    catch (error) {

        console.warn(error);
        return false;
    }
}


// ----------------------------------------------------------
// Load the book content of an item from the user's collection.
// ----------------------------------------------------------
async function loadBook(bid) {

    try {
        var response = await fetch(`/collection/book/${bid}`, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.ok) {
            book = await response.json();
            return true;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationsbr.hasOwnProperty(`httpError${response.status}`)) {
            console.error(`httpError${response.status}`);
            return false;
        } else {
            console.error(`httpError${response.status}`);
            return false;
        }
    }
    catch (error) {

        console.warn(error);
        return false;
    }
}


// ----------------------------------------------------------
// Load a chapter synchronization sidecar through the API. The API is the
// same origin as the reader, which avoids depending on Blob Storage CORS.
// ----------------------------------------------------------
async function loadAudioSynchronization(bid, chapterIndex, fallbackUrl) {

    try {
        const response = await fetch(`/collection/book/${bid}/chapter/${chapterIndex}/audio-synchronization`, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.ok)
            return await response.json();

        console.warn(`Unable to load audio synchronization for chapter ${chapterIndex}: ${response.status}.`);
    }
    catch (error) {
        console.warn(`Unable to load audio synchronization for chapter ${chapterIndex}.`, error);
    }

    // Supports an already-running API while the same-origin endpoint is being
    // deployed. The normal path above avoids this cross-origin request.
    if (fallbackUrl) {
        try {
            const response = await fetch(fallbackUrl);
            if (response.ok)
                return await response.json();
        }
        catch (error) {
            console.warn(`Unable to load the direct synchronization file for chapter ${chapterIndex}.`, error);
        }
    }

    return null;
}


// ----------------------------------------------------------
// Download the PDF book from the user's collection.
// ----------------------------------------------------------
async function downloadPdfBook(bid) {

    try {
        var response = await fetch(`/collection/book/${bid}/pdf`, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.ok) {
            var data = await response.json();
            console.warn(data);
            window.open(data.url, '_blank');
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationsbr.hasOwnProperty(`httpError${response.status}`)) {
            console.error(`httpError${response.status}`);
            return false;
        } else {
            console.error(`httpError${response.status}`);
            return false;
        }
    }
    catch (error) {

        console.warn(error);
        return false;
    }
}

// Get a signed URL for the EPUB book from the user's collection.
async function getEpubBookUrl(bid) {
    try {
        var response = await fetch(`/collection/book/${bid}/epub`, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.ok) {
            var data = await response.json();
            return data.url;
        } else if (response.status == '401') {
            checkAccessToken();
        }

        console.error(`httpError${response.status}`);
    }
    catch (error) {
        console.warn(error);
    }

    return null;
}

