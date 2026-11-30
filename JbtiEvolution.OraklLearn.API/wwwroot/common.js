const lockedMaintenanceDialogText = {
    fr: {
        title: 'maintenanceTitle',
        message: 'maintenanceMessage',
        button: 'maintenanceOk'
    },
    en: {
        title: 'maintenanceTitle',
        message: 'maintenanceMessage',
        button: 'maintenanceOk'
    }
};

const lockedMaintenanceRedirectStorageKey = 'orakllearn-maintenance-locked-423-redirect';

function markLockedMaintenanceRedirectRequested() {
    try {
        sessionStorage.setItem(lockedMaintenanceRedirectStorageKey, '1');
    } catch {
        // Some browsers can disable sessionStorage; the query string remains as a fallback.
    }
}

function consumeLockedMaintenanceRedirectRequest() {
    try {
        if (sessionStorage.getItem(lockedMaintenanceRedirectStorageKey) !== '1') {
            return false;
        }

        sessionStorage.removeItem(lockedMaintenanceRedirectStorageKey);
        return true;
    } catch {
        return false;
    }
}

function clearLockedMaintenanceRedirectRequest() {
    try {
        sessionStorage.removeItem(lockedMaintenanceRedirectStorageKey);
    } catch {
    }
}

function clearLockedMaintenanceRedirectQueryParameter() {
    try {
        const url = new URL(window.location.href);
        if (!url.searchParams.has('maintenanceLocked423')) {
            return;
        }

        url.searchParams.delete('maintenanceLocked423');
        window.history.replaceState(window.history.state, document.title, `${url.pathname}${url.search}${url.hash}`);
    } catch {
    }
}

function getLockedMaintenanceLanguage() {
    try {
        if (typeof lang === 'string' && lang.trim() !== '') {
            return lang === 'en' ? 'en' : 'fr';
        }
    } catch {
        // Fall back to the browser locale when the page language is not initialized yet.
    }

    return (navigator.language || 'fr').toLowerCase().startsWith('en') ? 'en' : 'fr';
}

function getLockedMaintenanceText() {
    const language = getLockedMaintenanceLanguage();
    const dictionary = typeof translations === 'object' && translations ? translations : {};
    const read = (key) => dictionary[key]?.[language] || dictionary[key]?.fr || dictionary[key]?.en || key;

    return {
        title: read('maintenanceTitle'),
        message: read('maintenanceMessage'),
        button: read('maintenanceOk')
    };
}

function isLockedMaintenanceRedirectRequested() {
    try {
        if (new URLSearchParams(window.location.search).get('maintenanceLocked423') === '1') {
            clearLockedMaintenanceRedirectRequest();
            return true;
        }
    } catch {
    }

    return consumeLockedMaintenanceRedirectRequest();
}

function isPortalIndexPage() {
    try {
        const pathname = (window.location.pathname || '').toLowerCase();
        return pathname === '/' || pathname.endsWith('/index.html');
    } catch {
        return false;
    }
}

function redirectToLockedMaintenanceIndex() {
    if (isPortalIndexPage()) {
        return false;
    }

    markLockedMaintenanceRedirectRequested();

    const url = new URL('/index.html', window.location.origin);
    url.searchParams.set('maintenanceLocked423', '1');

    window.location.replace(url.toString());
    return true;
}

function ensureLockedMaintenanceOverlayStyle() {
    if (document.getElementById('locked-maintenance-style')) {
        return;
    }

    const style = document.createElement('style');
    style.id = 'locked-maintenance-style';
    style.textContent = `
        .locked-maintenance-overlay {
            align-items: center;
            background: rgba(0, 0, 0, 0.55);
            display: none;
            inset: 0;
            justify-content: center;
            padding: 24px;
            position: fixed;
            z-index: 2147483647;
        }

        .locked-maintenance-window {
            background: white;
            border-radius: 12px;
            box-shadow: 0 24px 60px rgba(0, 0, 0, 0.28);
            color: #111;
            display: flex;
            flex-direction: column;
            max-width: 560px;
            overflow: hidden;
            width: min(100%, 560px);
        }

        .locked-maintenance-title {
            background-color: #004085;
            color: white;
            font-size: 20px;
            font-weight: normal;
            margin: 0;
            padding: 10px 14px;
        }

        .locked-maintenance-body {
            font-size: 16px;
            line-height: 1.5;
            padding: 18px 18px 8px;
        }

        .locked-maintenance-actions {
            display: flex;
            justify-content: flex-end;
            padding: 0 18px 18px;
        }

        .locked-maintenance-button {
            min-width: 96px;
        }
    `;

    document.head.appendChild(style);
}

function ensureLockedMaintenanceOverlay() {
    let overlay = document.getElementById('lockedMaintenanceOverlay');
    if (overlay) {
        return overlay;
    }

    ensureLockedMaintenanceOverlayStyle();

    overlay = document.createElement('div');
    overlay.id = 'lockedMaintenanceOverlay';
    overlay.className = 'locked-maintenance-overlay';
    overlay.setAttribute('role', 'presentation');

    const windowNode = document.createElement('section');
    windowNode.className = 'locked-maintenance-window';
    windowNode.setAttribute('role', 'dialog');
    windowNode.setAttribute('aria-modal', 'true');
    windowNode.setAttribute('aria-labelledby', 'lockedMaintenanceTitle');
    windowNode.setAttribute('aria-describedby', 'lockedMaintenanceMessage');

    const title = document.createElement('h2');
    title.id = 'lockedMaintenanceTitle';
    title.className = 'locked-maintenance-title';
    windowNode.appendChild(title);

    const body = document.createElement('div');
    body.className = 'locked-maintenance-body';
    const message = document.createElement('p');
    message.id = 'lockedMaintenanceMessage';
    message.style.margin = '0';
    body.appendChild(message);
    windowNode.appendChild(body);

    const actions = document.createElement('div');
    actions.className = 'locked-maintenance-actions';
    const closeButton = document.createElement('button');
    closeButton.id = 'lockedMaintenanceCloseButton';
    closeButton.className = 'locked-maintenance-button';
    closeButton.type = 'button';
    closeButton.addEventListener('click', hideLockedMaintenanceOverlay);
    actions.appendChild(closeButton);
    windowNode.appendChild(actions);

    overlay.appendChild(windowNode);
    overlay.addEventListener('click', (event) => {
        if (event.target === overlay) {
            hideLockedMaintenanceOverlay();
        }
    });

    document.addEventListener('keydown', (event) => {
        if (event.key === 'Escape' && overlay.style.display === 'flex') {
            event.preventDefault();
            hideLockedMaintenanceOverlay();
        }
    });

    document.body.appendChild(overlay);
    return overlay;
}

function showLockedMaintenanceOverlay() {
    if (redirectToLockedMaintenanceIndex()) {
        return;
    }

    const overlay = ensureLockedMaintenanceOverlay();
    const text = getLockedMaintenanceText();

    document.getElementById('lockedMaintenanceTitle').innerText = text.title;
    document.getElementById('lockedMaintenanceMessage').innerText = text.message;
    document.getElementById('lockedMaintenanceCloseButton').innerText = text.button;

    overlay.style.display = 'flex';
    document.getElementById('lockedMaintenanceCloseButton').focus();
}

function hideLockedMaintenanceOverlay() {
    const overlay = document.getElementById('lockedMaintenanceOverlay');
    if (overlay) {
        overlay.style.display = 'none';
    }
}

(function installLockedMaintenanceRedirectPreview() {
    if (typeof window === 'undefined' || window.__lockedMaintenanceRedirectPreviewInstalled === true) {
        return;
    }

    const openPreview = () => {
        if (isLockedMaintenanceRedirectRequested()) {
            showLockedMaintenanceOverlay();
            clearLockedMaintenanceRedirectQueryParameter();
        }
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', openPreview, { once: true });
    } else {
        openPreview();
    }

    window.__lockedMaintenanceRedirectPreviewInstalled = true;
})();

(function installLockedMaintenanceFetchInterceptor() {
    if (typeof window === 'undefined' || typeof window.fetch !== 'function' || window.__lockedMaintenanceFetchInstalled === true) {
        return;
    }

    const originalFetch = window.fetch.bind(window);

    window.fetch = async function (...args) {
        const response = await originalFetch(...args);

        if (response?.status === 423) {
            if (redirectToLockedMaintenanceIndex()) {
                return response;
            }

            showLockedMaintenanceOverlay();
        }

        return response;
    };

    window.__lockedMaintenanceFetchInstalled = true;
})();

// ------------------------------------------------------------------------
// Converts a French input string into a 4-character Soundex code for 
// phonetic matching.
// ------------------------------------------------------------------------
function frenchSoundex(input) {

    // Normalize input to uppercase and remove accents
    const normalize = (str) =>
        str.normalize("NFD").replace(/[\u0300-\u036f]/g, "").toUpperCase();

    const normalizedInput = normalize(input);

    // Step 1: Remove common silent letters at the end of the word
    const trimSilentLetters = (str) => str.replace(/(?:T|S|X|D|P|G|Z|E)$/, '');
    const trimmedInput = trimSilentLetters(normalizedInput);

    // French-specific consonant mapping
    const mappings = {
        A: '', E: '', I: '', O: '', U: '', Y: '', H: '', W: '',
        B: '1', P: '1', F: '1', V: '1',
        C: '2', K: '2', Q: '2', G: '2', J: '2',
        S: '2', Z: '2', X: '2', T: '3', D: '3',
        L: '4', M: '5', N: '5', R: '6'
    };

    // Step 2: Get the first letter
    const firstLetter = trimmedInput.charAt(0);

    // Step 3: Convert remaining characters using the mapping
    const encoded = trimmedInput
        .split('')
        .map((char, index) => mappings[char] || '')
        .filter((value, index, arr) => index === 0 || value !== arr[index - 1])
        .join('');

    // Step 4: Replace the first character with the original first letter
    const soundex = firstLetter + encoded.substring(1);

    // Step 5: Pad or trim to ensure length is 4
    return soundex.padEnd(4, '0').substring(0, 4);
}


// ------------------------------------------------------------------------
// Checks if all words in the secret phrase phonetically match words in
// the input phrase using French Soundex.
// ------------------------------------------------------------------------
function matchWords(inputPhrase, secretPhrase) {

    const inputWords = inputPhrase.split(/\s+/);
    const secretWords = secretPhrase.split(/\s+/);

    const inputSoundexes = inputWords.map(word => frenchSoundex(word));
    const secretSoundexes = secretWords.map(word => frenchSoundex(word));

    const matches = inputSoundexes.filter(inputSoundex =>
        secretSoundexes.includes(inputSoundex)
    );

    return matches.length === secretWords.length;
}


// ------------------------------------------------------------------------
// Determines the device type (Android, iOS, or Unknown) based on the 
// user agent.
// ------------------------------------------------------------------------
function getDeviceType() {
    const userAgent = navigator.userAgent || navigator.vendor || window.opera;

    if (/android/i.test(userAgent)) {
        return "Android";
    }

    if (/iPad|iPhone|iPod/.test(userAgent) && !window.MSStream) {
        return "iOS";
    }

    return "Unknown";
}


// ------------------------------------------------------------------------
// Removes the ending period from a string if it exists.
// ------------------------------------------------------------------------
function removeEndingPeriod(text) {

    if (text.endsWith('.'))
        return text.slice(0, -1);

    return text;
}


// ------------------------------------------------------------------------
// Delays execution for a specified number of milliseconds.
// ------------------------------------------------------------------------
function sleep(ms) {
    return new Promise(resolve => setTimeout(resolve, ms));
}


// ------------------------------------------------------------------------
// Randomly shuffles the elements of an array using multiple iterations for 
// thorough randomness.
// ------------------------------------------------------------------------
function shuffleArray(array) {

    if (typeof suffleEnabled !== 'undefined' && !suffleEnabled)
        return array;

    function _shuffle(array) {
        const shuffled = [...array]; // Create a copy to avoid mutating the original array

        for (let i = shuffled.length - 1; i > 0; i--) {

            const randomIndex = Math.floor(Math.random() * (i + 1));
            [shuffled[i], shuffled[randomIndex]] = [shuffled[randomIndex], shuffled[i]];
        }

        return shuffled;
    }

    var _array = array;

    for (var ia = 0; ia < 40; ia++)
        _array = _shuffle(_array);

    return _array;
}


// ------------------------------------------------------------------------
// Marks the given input as answered if not already marked and updates 
// the banner.
// ------------------------------------------------------------------------
function markAnswered(input) {
    if (done) return;

    if (!answeredIds.includes(input))
        answeredIds.push(input);

    updateBanner();
}


// ------------------------------------------------------------------------
// Removes the given input from the answered list if present and updates 
// the banner.
// ------------------------------------------------------------------------
function unmarkAnswered(input) {
    if (done) return;

    if (answeredIds.includes(input))
        answeredIds.pop(input);

    updateBanner();
}


// ------------------------------------------------------------------------
// Updates the text content of elements based on the selected language 
// using translation dictionary.
// ------------------------------------------------------------------------
const switchLanguage = () => {

    const localLanguage = getLocalStorageItem(settingsPrefix1 + 'selLanguage', '');
    const queryLanguage = new URLSearchParams(window.location.search).get('lang')?.toLowerCase();

    lang = localLanguage === 'fr' || localLanguage === 'en'
        ? localLanguage
        : (queryLanguage === 'fr' || queryLanguage === 'en' ? queryLanguage : 'en');
    
    document.querySelectorAll("[data-translate]").forEach(el => {
        const key = el.dataset.translate;

        try {
            el.textContent = translations[key][lang];
        } catch {
            console.error(`Text not found '${key}' in '${lang}'`);
        }
    });
};


// ------------------------------------------------------------------------
// Creates a seeded random number generator using the Linear Congruential
// Generator algorithm.
// ------------------------------------------------------------------------
function createSeededRandom(seed) {
    return function () {
        // Linear Congruential Generator (LCG) algorithm
        const a = 1664525;
        const c = 1013904223;
        const m = 2 ** 32;

        seed = (seed * a + c) % m; // Update seed
        return seed / m; // Scale to range [0, 1)
    };
}


// ------------------------------------------------------------------------
// Generates a random integer within a range [min, max] using a seeded 
// random generator.
// ------------------------------------------------------------------------
function getRandomIntWithSeed(seed, min = 0, max = 10) {
    const randomGenerator = createSeededRandom(seed);
    const randomValue = randomGenerator(); // Get a random value
    return Math.floor(min + randomValue * (max - min + 1)); // Scale and return as an integer
}


// ------------------------------------------------------------------------
// Returns the day (digit) and month (text) from a given date string in the
// specified language.
// ------------------------------------------------------------------------
function getDayAndMonth(dateString, language) {

    const date = new Date(dateString);

    if (isNaN(date)) {
        throw new Error('Invalid date string');
    }

    const day = date.getDate();
    const month = date.toLocaleString(language, { month: 'long' });

    if (language === 'fr')
        return `${day} ${month}`;

    return `${month} ${day}`;
}


// ------------------------------------------------------------------------
// Convert a datetime string in the format yyyyMMdd-HHmmss to a JavaScript Date object
// ------------------------------------------------------------------------
function stringToDate(dateString) {

    // Validate format: should be 15 characters with a hyphen at position 8
    if (!/^\d{8}-\d{6}$/.test(dateString)) {
        throw new Error("Invalid format. Expected format: yyyyMMdd-HHmmss");
    }

    const year = dateString.slice(0, 4);
    const month = dateString.slice(4, 6);
    const day = dateString.slice(6, 8);
    const hours = dateString.slice(9, 11);
    const minutes = dateString.slice(11, 13);
    const seconds = dateString.slice(13, 15);

    return new Date(`${year}-${month}-${day}T${hours}:${minutes}:${seconds}`);
}


// ---------------------------------------------------------------------------------------
// Validate if the value is a valid GUID.
// ---------------------------------------------------------------------------------------
function isValidGUID(guid) {

    const guidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

    return guidPattern.test(guid);
}


// ---------------------------------------------------------------------------------------
// Retrieve a parameter value from the URL.
// ---------------------------------------------------------------------------------------
function getQueryParam(key) {

    const params = new URLSearchParams(window.location.search);

    if (params)
        return params.get(key) != null ? params.get(key) : '';
    else
        return '';
}


// ---------------------------------------------------------------------------------------
// Creates and appends a styled circular link element to access the specified module URL.
// ---------------------------------------------------------------------------------------
function appendCircledModuleLink(container, moduleUrl, imageUrl, text) {

    const a = document.createElement('a');
    a.href = moduleUrl;
    container.appendChild(a);

    const circleContainer = document.createElement('div');
    circleContainer.classList.add('no-select');
    circleContainer.style.maxWidth = '400px';
    a.appendChild(circleContainer);

    const circle = document.createElement('div');
    circle.style.width = '80%';
    circle.style.boxShadow = '2px 0px 8px #004085';
    circle.style.marginLeft = '3px';
    circle.style.height = '170px';
    circle.style.borderRadius = '20px';
    circle.style.display = 'flex';
    circle.style.flexDirection = 'column';
    circle.style.alignItems = 'center';
    circle.style.justifyContent = 'center';
    circle.style.marginTop = '10px';
    circle.style.marginBottom = '10px';
    circle.style.justifySelf = 'left';
    circle.style.textAlign = 'center';
    circle.style.backgroundColor = 'white';
    circleContainer.appendChild(circle);

    const img = document.createElement('img');
    img.src = imageUrl;
    img.width = 64;
    img.height = 64;
    circle.appendChild(img);

    const label = document.createElement('div');
    label.innerText = text;
    label.style.textDecorationLine = 'underline';
    label.style.fontWeight = 'bold';
    label.style.fontSize = '20px';
    label.style.marginLeft = '12px';
    label.style.marginRight = '12px';
    label.style.color = '#081e30';
    label.style.marginTop = '10px';
    circle.appendChild(label);
}


// ---------------------------------------------------------------------------------------
// Clears all key-value pairs saved in the browser's local storage that are filtered by a prefix
// ---------------------------------------------------------------------------------------
function clearLocalStorageItems(prefix) {

    const matchingItems = [];

    for (let i = 0; i < localStorage.length; i++) {

        const key = localStorage.key(i);

        if (key.startsWith(prefix)) {
            const value = localStorage.getItem(key);
            matchingItems.push({ key, value });
        }
    }

    matchingItems.forEach(item => localStorage.removeItem(item.key));
}


// ----------------------------------------------------------
// Try to read saved data from the browser's local storage. 
// If the data does not exist, return the default value.
// ----------------------------------------------------------
function getLocalStorageItem(key, defaultValue) {

    const value = localStorage.getItem(key);
    let adjustedValue = value !== null ? value : defaultValue;

    if (adjustedValue == 'INVALID_VALUE')
        alert(key);

    if (adjustedValue == 'null')
        adjustedValue = '';

    return adjustedValue;
}


// ----------------------------------------------------------
// Append the capability to calculate remaining characters 
// for the text area.
// ----------------------------------------------------------
function appendRemainingChars(container, maxLength, textArea) {

    var singular = translations['remainingSingular'][lang];
    var plurial = translations['remainingPlurial'][lang];

    const label = document.createElement('div');
    label.classList.add('remaining-chars');
    label.textContent = `${maxLength} ${plurial}`;
    container.appendChild(label);

    textArea.addEventListener('input', () => {
        let remaining = maxLength - textArea.value.length;
        let text = remaining > 1 ? plurial : singular;

        label.textContent = `${remaining} ${text}`;
    });


    // Forces the first calculation
    const event = new Event("input", { bubbles: true });
    textArea.dispatchEvent(event);

    return label;
}


function timeToString() {

    const now = new Date();

    const year = now.getFullYear();
    const month = String(now.getMonth() + 1).padStart(2, '0'); // Months are zero-based
    const day = String(now.getDate()).padStart(2, '0');

    const hours = String(now.getHours()).padStart(2, '0');
    const minutes = String(now.getMinutes()).padStart(2, '0');
    const seconds = String(now.getSeconds()).padStart(2, '0');
    const milliseconds = String(now.getMilliseconds()).padStart(3, '0');

    return `${year}-${month}-${day}T${hours}:${minutes}:${seconds}.${milliseconds}`;
}


// ----------------------------------------------------------
// Concatenate external reference properties into a unified text string.
// ----------------------------------------------------------
function referenceToString(ref, titleLen = 125) {

    let line = "";

    function append(text) {

        if (text == null || text == '')
            return;

        if (line != '')
            line = line + ', ' + text;
        else
            line = text;
    }

    ref.author.forEach(aut => append(aut));
    append(ref.parutiondate);
    ref.title?.lengh > 125 ? append(ref.title.substring(0, titleLen) + '...') : append(ref.title);
    append(ref.publisher);

    return line;
}
