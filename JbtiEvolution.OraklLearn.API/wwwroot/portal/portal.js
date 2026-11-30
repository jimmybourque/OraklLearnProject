const portalGroupColors = {
    generator: '#3f6f68',
    editor: '#5b5f7d',
    reading: '#6f5f3f',
    settings: '#5f6b72'
};

// The promotional site can provide the initial language through ?lang=fr|en.
// This variable is updated when the portal is loaded again after authentication.
let lang = 'en';

const portalModules = [
    {
        key: 'generateBook',
        titleKey: 'generateBookTitle',
        descriptionKey: 'generateBookDescription',
        group: 'generator',
        href: 'generator.html?p=bookgen&authv=portal-callback-20260620',
        icon: 'images/menu/book-generator.png'
    },
    {
        key: 'deepenBook',
        titleKey: 'deepenBookTitle',
        descriptionKey: 'deepenBookDescription',
        group: 'generator',
        href: 'generator.html?p=bookdeep&authv=portal-callback-20260620',
        icon: 'images/menu/book-deeper.png'
    },
    {
        key: 'generateExam',
        titleKey: 'generateExamTitle',
        descriptionKey: 'generateExamDescription',
        group: 'generator',
        href: 'generator.html?p=examgen&authv=portal-callback-20260620',
        icon: 'images/menu/exam-generator.png'
    },
    {
        key: 'editBook',
        titleKey: 'editBookTitle',
        descriptionKey: 'editBookDescription',
        group: 'editor',
        href: 'bookeditor.html?authv=portal-callback-20260620',
        icon: 'images/menu/book-editor.png'
    },
    {
        key: 'editExam',
        titleKey: 'editExamTitle',
        descriptionKey: 'editExamDescription',
        group: 'editor',
        href: 'exameditor.html?authv=portal-callback-20260620',
        icon: 'images/menu/exam-editor.png'
    },
    {
        key: 'readBook',
        titleKey: 'readBookTitle',
        descriptionKey: 'readBookDescription',
        group: 'reading',
        href: 'bookreader.html?authv=portal-callback-20260620',
        icon: 'images/menu/book-reader.png'
    },
    {
        key: 'studyExam',
        titleKey: 'studyExamTitle',
        descriptionKey: 'studyExamDescription',
        group: 'reading',
        href: 'examrevision.html?authv=portal-callback-20260620',
        icon: 'images/menu/exam-revision.png'
    },
    {
        key: 'settings',
        titleKey: 'settingsTitle',
        descriptionKey: 'settingsDescription',
        group: 'settings',
        href: 'settings.html?authv=portal-callback-20260620',
        icon: 'images/menu/settings.png'
    }
];

const portalFinanceGroups = [
    {
        titleKey: 'costingCredit',
        fields: [
            { name: 'minimum', titleKey: 'costingMinimum' }
        ]
    },
    {
        titleKey: 'costingBook',
        fields: [
            { name: 'finetune', titleKey: 'costingFinetune' },
            { name: 'imageBook', titleKey: 'costingImageBook' },
            { name: 'bookStructure', titleKey: 'costingBookStructure' },
            { name: 'deepStructure', titleKey: 'costingDeepStructure' }
        ]
    },
    {
        titleKey: 'costingSection',
        fields: [
            { name: 'sectionText', titleKey: 'costingSectionText' },
            { name: 'sectionAudio', titleKey: 'costingSectionAudio' },
            { name: 'sectionQuiz', titleKey: 'costingSectionQuiz' }
        ]
    },
    {
        titleKey: 'costingChapter',
        fields: [
            { name: 'chapterImage', titleKey: 'costingChapterImage' },
            { name: 'chapterTextBase', titleKey: 'costingChapterTextBase' },
            { name: 'chapterTextLevel', titleKey: 'costingChapterTextLevel', helpKey: 'costingChapterTextLevelHelp' },
            { name: 'chapterAudioBase', titleKey: 'costingChapterAudioBase' },
            { name: 'chapterAudioLevel', titleKey: 'costingChapterAudioLevel', helpKey: 'costingChapterAudioLevelHelp' }
        ]
    },
    {
        titleKey: 'costingExam',
        fields: [
            { name: 'examChapter', titleKey: 'costingExamChapter' },
            { name: 'exam25Questions', titleKey: 'costingExam25Questions' }
        ]
    }
];

let portalCollectionsRequestId = 0;
let portalProfileRequestId = 0;
let portalSession = null;
let portalProfileFinance = null;
let portalProfileEvents = [];
let portalCostingLastFocus = null;
let portalEventsLastFocus = null;
let portalLoginRequiredLastFocus = null;
let portalDeleteConfirmLastFocus = null;
let portalDeleteConfirmIsOpen = false;
let portalCatalogLastFocus = null;
let portalCatalogSummaryLastFocus = null;
let portalCatalogSearchTimer = null;
let portalCatalogSearchRequestId = 0;
let portalCollectionContentKeys = new Set();
let portalServiceVersion = '';
const portalLockedMaintenanceRedirectStorageKey = 'orakllearn-maintenance-locked-423-redirect';

async function loadPortalServiceVersion() {
    try {
        const version = await getServiceVersion();
        portalServiceVersion = version;
        const target = document.getElementById('portalServiceVersion');
        if (target && typeof version === 'string' && version.trim() !== '') {
            target.textContent = `Version ${version}`;
            target.hidden = false;
        }
    } catch {
        // Version information is non-essential to the portal experience.
    }
}

function consumePortalLockedMaintenanceRedirectRequest() {
    try {
        if (sessionStorage.getItem(portalLockedMaintenanceRedirectStorageKey) !== '1') {
            return false;
        }

        sessionStorage.removeItem(portalLockedMaintenanceRedirectStorageKey);
        return true;
    } catch {
        return false;
    }
}

function clearPortalLockedMaintenanceRedirectRequest() {
    try {
        sessionStorage.removeItem(portalLockedMaintenanceRedirectStorageKey);
    } catch {
    }
}

function clearPortalLockedMaintenanceRedirectQueryParameter() {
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

function isPortalLockedMaintenanceRedirectRequested() {
    try {
        if (new URLSearchParams(window.location.search).get('maintenanceLocked423') === '1') {
            clearPortalLockedMaintenanceRedirectRequest();
            return true;
        }
    } catch {
    }

    return consumePortalLockedMaintenanceRedirectRequest();
}

function getPortalMaintenanceText() {
    const translated = typeof getPortalText === 'function' ? getPortalText().text : {};
    return {
        title: translated.portalMaintenanceTitle || 'portalMaintenanceTitle',
        message: translated.portalMaintenanceMessage || 'portalMaintenanceMessage',
        button: translated.portalMaintenanceOk || 'portalMaintenanceOk'
    };
}

function ensurePortalMaintenanceDialog() {
    let dialog = document.getElementById('portalMaintenanceDialog');
    if (dialog) {
        return dialog;
    }

    const text = getPortalMaintenanceText();
    dialog = document.createElement('div');
    dialog.className = 'portal-login-required-dialog portal-maintenance-dialog';
    dialog.id = 'portalMaintenanceDialog';
    dialog.hidden = true;

    const backdrop = document.createElement('div');
    backdrop.className = 'portal-event-backdrop';
    backdrop.dataset.portalMaintenanceClose = 'true';
    dialog.appendChild(backdrop);

    const windowElement = document.createElement('section');
    windowElement.className = 'portal-login-required-window portal-maintenance-window';
    windowElement.setAttribute('role', 'dialog');
    windowElement.setAttribute('aria-modal', 'true');
    windowElement.setAttribute('aria-labelledby', 'portalMaintenanceTitle');
    windowElement.setAttribute('aria-describedby', 'portalMaintenanceMessage');

    const header = document.createElement('header');
    header.className = 'portal-event-header';
    const headerContent = document.createElement('div');
    const title = document.createElement('h2');
    title.id = 'portalMaintenanceTitle';
    title.textContent = text.title;
    headerContent.appendChild(title);
    header.appendChild(headerContent);
    windowElement.appendChild(header);

    const content = document.createElement('div');
    content.className = 'portal-login-required-content portal-maintenance-content';
    const message = document.createElement('p');
    message.id = 'portalMaintenanceMessage';
    message.textContent = text.message;
    content.appendChild(message);
    windowElement.appendChild(content);

    const footer = document.createElement('footer');
    footer.className = 'portal-event-footer portal-login-required-actions portal-maintenance-actions';
    const closeButton = document.createElement('button');
    closeButton.id = 'portalMaintenanceCloseButton';
    closeButton.className = 'portal-auth-button';
    closeButton.type = 'button';
    closeButton.textContent = text.button;
    closeButton.addEventListener('click', hidePortalMaintenanceDialog);
    footer.appendChild(closeButton);
    windowElement.appendChild(footer);

    dialog.appendChild(windowElement);
    dialog.addEventListener('click', (event) => {
        if (event.target?.dataset?.portalMaintenanceClose === 'true') {
            hidePortalMaintenanceDialog();
        }
    });

    document.addEventListener('keydown', (event) => {
        if (event.key === 'Escape' && dialog && !dialog.hidden) {
            event.preventDefault();
            hidePortalMaintenanceDialog();
        }
    });

    document.body.appendChild(dialog);
    return dialog;
}

function showPortalMaintenanceDialog() {
    const dialog = ensurePortalMaintenanceDialog();
    const text = getPortalMaintenanceText();
    const title = document.getElementById('portalMaintenanceTitle');
    const message = document.getElementById('portalMaintenanceMessage');
    const closeButton = document.getElementById('portalMaintenanceCloseButton');

    if (title) title.textContent = text.title;
    if (message) message.textContent = text.message;
    if (closeButton) closeButton.textContent = text.button;

    dialog.hidden = false;
    closeButton?.focus();
}

function hidePortalMaintenanceDialog() {
    const dialog = document.getElementById('portalMaintenanceDialog');
    if (dialog) {
        dialog.hidden = true;
    }
}

(function installPortalLockedMaintenanceRedirectPreview() {
    if (typeof window === 'undefined' || window.__portalLockedMaintenanceRedirectPreviewInstalled === true) {
        return;
    }

    const openPreview = () => {
        if (isPortalLockedMaintenanceRedirectRequested()) {
            showPortalMaintenanceDialog();
            clearPortalLockedMaintenanceRedirectQueryParameter();
        }
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', openPreview, { once: true });
    } else {
        openPreview();
    }

    window.__portalLockedMaintenanceRedirectPreviewInstalled = true;
})();

function createPortalHttpError(response, message = '') {
    const error = new Error(message || `HTTP ${response.status}`);
    error.status = response.status;
    return error;
}

(function installPortalLockedMaintenanceFetchInterceptor() {
    if (typeof window === 'undefined' || typeof window.fetch !== 'function' || window.__portalLockedMaintenanceFetchInstalled === true) {
        return;
    }

    const originalFetch = window.fetch.bind(window);

    window.fetch = async function (...args) {
        const response = await originalFetch(...args);

        if (response?.status === 423) {
            showPortalMaintenanceDialog();
        }

        return response;
    };

    window.__portalLockedMaintenanceFetchInstalled = true;
})();

function getUserSettingsLanguage() {
    try {
        const localLanguage = localStorage.getItem('user-settings-selLanguage')?.trim().toLowerCase();
        if (localLanguage === 'fr' || localLanguage === 'en') {
            return localLanguage;
        }
    } catch {
    }

    return null;
}

function getStoredPortalLanguage() {
    try {
        const queryLanguage = new URLSearchParams(window.location.search).get('lang')?.toLowerCase();
        const isConnected = portalSession?.isAuthenticated === true;

        // An anonymous visitor arrives from the promotional site. Keep the
        // language from its URL instead of reusing a previous user's setting.
        if (!isConnected && (queryLanguage === 'fr' || queryLanguage === 'en')) {
            lang = queryLanguage;
            return lang;
        }

        const userSettingsLanguage = getUserSettingsLanguage();
        if (isConnected && userSettingsLanguage) {
            lang = userSettingsLanguage;
            return lang;
        }

        if (queryLanguage === 'fr' || queryLanguage === 'en') {
            lang = queryLanguage;
            return lang;
        }
    } catch {
    }

    lang = 'en';
    return lang;
}

async function loadPortalSession() {
    try {
        const response = await fetch('/auth/me', {
            method: 'GET',
            redirect: 'manual',
            headers: {
                'Content-Type': 'application/json'
            }
        });

        if (response.status === 403) {
            window.location.assign('/auth/access-denied');
            portalSession = null;
            return null;
        }

        if (isPortalAuthenticationRedirect(response) || response.status === 401 || !response.ok) {
            portalSession = null;
            return null;
        }

        portalSession = await response.json();
        return portalSession;
    } catch {
        portalSession = null;
        return null;
    }
}

function isPortalAuthenticationRedirect(response) {
    return response.type === 'opaqueredirect' ||
        (response.status >= 300 && response.status < 400);
}

function getPortalAccessToken() {
    return portalSession?.isAuthenticated ? portalSession : null;
}

function getPortalAccount(session) {
    return {
        fullName: session?.name || session?.email || ''
    };
}

function getPortalLoginUrl() {
    const returnUrl = `${window.location.pathname}${window.location.search}${window.location.hash}`;
    return `/auth/login?returnUrl=${encodeURIComponent(returnUrl)}`;
}

function loginToPortal() {
    window.location.assign(getPortalLoginUrl());
}

function logOffPortal() {
    window.location.assign('/auth/logout');
}

async function loadPortalProfile() {
    try {
        const response = await fetch('/profile', {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': getStoredPortalLanguage()
            }
        });

        if (!response.ok) {
            return null;
        }

        return await response.json();
    } catch {
        return null;
    }
}

function getPortalText() {
    const language = getStoredPortalLanguage();
    const translations = typeof translationsp !== 'undefined' ? translationsp : {};
    const text = {};

    Object.keys(translations).forEach((key) => {
        text[key] = translations[key]?.[language] || translations[key]?.en || '';
    });

    return {
        language,
        text
    };
}

function clearElement(element) {
    while (element.firstChild) {
        element.removeChild(element.firstChild);
    }
}

function setPortalLibraryVisible(isVisible) {
    const library = document.getElementById('portalLibrary');
    if (library) {
        library.hidden = !isVisible;
    }
}

function clearPortalInput(id) {
    const input = document.getElementById(id);
    if (input) {
        input.value = '';
    }
}

function resetPortalCheckbox(id, checked = true) {
    const input = document.getElementById(id);
    if (input) {
        input.checked = checked;
    }
}

function clearPortalCollections() {
    portalCollectionsRequestId++;
    portalCollectionContentKeys = new Set();
    updatePortalCatalogCollectionActions();
    setPortalLibraryVisible(false);
    setPortalListStatus('portalBooksStatus', '', '');
    setPortalListStatus('portalProjectsStatus', '', '');
    clearPortalInput('portalBooksSearch');
    clearPortalInput('portalProjectsSearch');
    resetPortalCheckbox('portalFilterBooks');
    resetPortalCheckbox('portalFilterExams');

    ['portalBooksList', 'portalProjectsList'].forEach((listId) => {
        const list = document.getElementById(listId);
        if (list) {
            clearElement(list);
        }
    });
}

function clearPortalEvents() {
    portalProfileEvents = [];
    clearPortalInput('portalEventsSearch');
    setPortalListStatus('portalEventsStatus', '', '');

    const list = document.getElementById('portalEventsList');
    if (list) {
        clearElement(list);
    }
}

function clearPortalCosting() {
    portalProfileFinance = null;

    const content = document.getElementById('portalCostingContent');
    if (content) {
        clearElement(content);
    }
}

function createPortalAuthButton(text, onClick) {
    const button = document.createElement('button');
    button.className = 'portal-auth-button';
    button.type = 'button';
    button.textContent = text;
    button.addEventListener('click', onClick);
    return button;
}

async function refreshPortalDataForEvents(text, triggerButton) {
    const accessToken = getPortalAccessToken();
    if (!accessToken) {
        return false;
    }

    const { language } = getPortalText();
    const account = getPortalAccount(accessToken);
    const profileRequestId = ++portalProfileRequestId;

    if (triggerButton) {
        triggerButton.disabled = true;
        triggerButton.setAttribute('aria-busy', 'true');
    }

    const [profileResult] = await Promise.allSettled([
        loadPortalProfile(accessToken),
        renderPortalCollections(accessToken, text, language)
    ]);

    if (profileRequestId === portalProfileRequestId && getPortalAccessToken() === accessToken) {
        if (profileResult.status === 'fulfilled' && profileResult.value) {
            renderPortalAccount(account, profileResult.value, text);
        }
    }

    if (triggerButton && document.body.contains(triggerButton)) {
        triggerButton.disabled = false;
        triggerButton.removeAttribute('aria-busy');
    }

    return getPortalAccessToken() === accessToken;
}

function createPortalEventButton(text) {
    const button = document.createElement('button');
    button.className = 'portal-account-button';
    button.type = 'button';
    button.textContent = text.portalEventsButton;
    button.addEventListener('click', async () => {
        const refreshed = await refreshPortalDataForEvents(text, button);
        if (refreshed) {
            openPortalEventDialog(text);
        }
    });
    return button;
}

function createPortalCostingButton(text) {
    const button = document.createElement('button');
    button.className = 'portal-account-button';
    button.type = 'button';
    button.textContent = text.portalCostingButton;
    button.addEventListener('click', () => openPortalCostingDialog(text));
    return button;
}

function openPortalLoginRequiredDialog(text) {
    const dialog = document.getElementById('portalLoginRequiredDialog');
    const loginButton = document.getElementById('portalLoginRequiredLoginButton');
    if (!dialog) {
        return;
    }

    setText('portalLoginRequiredTitle', text.portalLoginRequiredTitle);
    setText('portalLoginRequiredMessage', text.portalLoginRequiredMessage);
    setText('portalLoginRequiredCancelButton', text.portalLoginRequiredCancel);
    setText('portalLoginRequiredLoginButton', text.portalLoginRequiredLogin);

    portalLoginRequiredLastFocus = document.activeElement;
    dialog.hidden = false;

    if (loginButton) {
        loginButton.focus();
    }
}

function closePortalLoginRequiredDialog() {
    const dialog = document.getElementById('portalLoginRequiredDialog');
    if (!dialog || dialog.hidden) {
        return;
    }

    dialog.hidden = true;

    if (portalLoginRequiredLastFocus && typeof portalLoginRequiredLastFocus.focus === 'function') {
        portalLoginRequiredLastFocus.focus();
    }

    portalLoginRequiredLastFocus = null;
}

function bindPortalLoginRequiredDialog() {
    const dialog = document.getElementById('portalLoginRequiredDialog');
    const cancelButton = document.getElementById('portalLoginRequiredCancelButton');
    const loginButton = document.getElementById('portalLoginRequiredLoginButton');

    if (cancelButton && cancelButton.dataset.closeBound !== 'true') {
        cancelButton.dataset.closeBound = 'true';
        cancelButton.addEventListener('click', closePortalLoginRequiredDialog);
    }

    if (loginButton && loginButton.dataset.loginBound !== 'true') {
        loginButton.dataset.loginBound = 'true';
        loginButton.addEventListener('click', loginToPortal);
    }

    if (dialog && dialog.dataset.closeBound !== 'true') {
        dialog.dataset.closeBound = 'true';
        dialog.addEventListener('click', (event) => {
            if (event.target?.dataset?.loginRequiredClose === 'true') {
                closePortalLoginRequiredDialog();
            }
        });
    }

    if (document.body.dataset.loginRequiredKeyBound !== 'true') {
        document.body.dataset.loginRequiredKeyBound = 'true';
        document.addEventListener('keydown', (event) => {
            const currentDialog = document.getElementById('portalLoginRequiredDialog');
            if (event.key === 'Escape' && currentDialog && !currentDialog.hidden) {
                closePortalLoginRequiredDialog();
            }
        });
    }
}

function createPortalSeparator() {
    const separator = document.createElement('span');
    separator.className = 'portal-account-separator';
    separator.textContent = '|';
    return separator;
}

function renderPortalAccount(account, profile, text) {
    const container = document.getElementById('portalAccount');
    if (!container) {
        return;
    }

    clearElement(container);

    const accountInfo = document.createElement('div');
    accountInfo.className = 'portal-account-info';

    const serviceVersion = document.createElement('span');
    serviceVersion.id = 'portalServiceVersion';
    serviceVersion.className = 'portal-service-version';
    serviceVersion.textContent = portalServiceVersion ? `Version ${portalServiceVersion}` : '';
    serviceVersion.hidden = !portalServiceVersion;
    accountInfo.appendChild(serviceVersion);

    if (portalServiceVersion) {
        const licenseNotice = document.createElement('span');
        licenseNotice.className = 'portal-license-notice';
        licenseNotice.textContent = lang === 'fr'
            ? 'UTILISATION COMMERCIALE INTERDITE'
            : 'COMMERCIAL USE PROHIBITED';
        accountInfo.appendChild(licenseNotice);
    }

    if (!account) {
        container.classList.add('portal-account-guest');
        portalProfileFinance = null;
        portalProfileEvents = [];
        container.appendChild(accountInfo);
        container.appendChild(createPortalAuthButton(text.authLogin, loginToPortal));
        return;
    }

    container.classList.remove('portal-account-guest');
    const creditCount = profile?.finance?.credits;
    portalProfileFinance = profile?.finance ?? null;
    portalProfileEvents = Array.isArray(profile?.events) ? profile.events : [];

    const identity = document.createElement('div');
    identity.className = 'portal-identity';

    const name = document.createElement('strong');
    name.textContent = account.fullName || text.authUnknownUser;
    identity.appendChild(name);

    const creditsBadge = document.createElement('div');
    creditsBadge.className = 'portal-credits';

    const creditsIcon = document.createElement('img');
    creditsIcon.alt = '';
    creditsIcon.src = 'images/intellinium-black-64p-icon.png';
    creditsIcon.width = 24;
    creditsIcon.height = 24;
    creditsBadge.appendChild(creditsIcon);

    const creditsText = document.createElement('span');
    creditsText.textContent = `${creditCount ?? text.authLoadingCredits} ${text.authCredits}`;
    creditsBadge.appendChild(creditsText);

    const accountActions = document.createElement('div');
    accountActions.className = 'portal-account-group portal-account-actions';
    accountActions.appendChild(createPortalCostingButton(text));
    accountActions.appendChild(createPortalEventButton(text));

    const accountSession = document.createElement('div');
    accountSession.className = 'portal-account-group portal-account-session';
    accountSession.appendChild(creditsBadge);

    const logOffButton = createPortalAuthButton(text.authLogoff, logOffPortal);
    logOffButton.classList.add('portal-logoff-button');

    accountInfo.appendChild(identity);
    container.appendChild(accountInfo);
    container.appendChild(accountActions);
    container.appendChild(accountSession);
    container.appendChild(logOffButton);

    const costingDialog = document.getElementById('portalCostingDialog');
    if (costingDialog && !costingDialog.hidden) {
        renderPortalCosting(text);
    }

    const eventDialog = document.getElementById('portalEventDialog');
    if (eventDialog && !eventDialog.hidden) {
        const { language } = getPortalText();
        renderPortalEvents(text, language);
    }
}

function setText(id, value) {
    const element = document.getElementById(id);
    if (element) {
        element.textContent = value;
    }
}

function getPortalModuleByKey(moduleKey) {
    return portalModules.find((moduleInfo) => moduleInfo.key === moduleKey) || null;
}

function guardPortalModuleNavigation(event, text) {
    if (getPortalAccessToken()) {
        return;
    }

    event.preventDefault();
    openPortalLoginRequiredDialog(text);
}

function renderPortalLearningNote(text) {
    const content = document.getElementById('portalLearningNoteContent');
    if (!content) {
        return;
    }

    clearElement(content);

    (text.portalLearningNoteParagraphs || []).forEach((paragraphParts) => {
        const paragraph = document.createElement('p');

        paragraphParts.forEach((part) => {
            if (typeof part === 'string') {
                paragraph.appendChild(document.createTextNode(part));
                return;
            }

            const moduleInfo = getPortalModuleByKey(part.moduleKey);
            if (!moduleInfo) {
                paragraph.appendChild(document.createTextNode(part.text || ''));
                return;
            }

            const link = document.createElement('a');
            link.href = moduleInfo.href;
            link.textContent = part.text || text[moduleInfo.titleKey] || '';
            link.addEventListener('click', (event) => guardPortalModuleNavigation(event, text));
            paragraph.appendChild(link);
        });

        content.appendChild(paragraph);
    });
}

function positionPortalLearningNote(isAuthenticated) {
    const filter = document.getElementById('moduleFilter')?.closest('.module-filter');
    const grid = document.getElementById('moduleGrid');
    const note = document.querySelector('.portal-learning-note');
    if (!filter || !grid || !note) {
        return;
    }

    if (isAuthenticated) {
        grid.after(note);
        return;
    }

    filter.before(note);
}

function getPortalGroupLabel(group, text) {
    return text[`group${group.charAt(0).toUpperCase()}${group.slice(1)}`];
}

function applyStaticTranslations(language, text) {
    document.documentElement.lang = language;
    document.title = text.documentTitle;
    setText('portalKicker', text.portalKicker);
    setText('portalSummary', text.portalSummary);
    setText('moduleFilterLabel', text.moduleFilterLabel);
    setText('portalBooksEyebrow', text.portalBooksEyebrow);
    setText('portalBooksTitle', text.portalBooksTitle);
    setText('portalBooksSearchLabel', text.portalSearchLabel);
    setText('portalFilterBooksLabel', text.portalFilterBooks);
    setText('portalFilterExamsLabel', text.portalFilterExams);
    setText('portalCatalogButton', text.portalCatalogAction);
    setText('portalCatalogFilterBooksLabel', text.portalFilterBooks);
    setText('portalCatalogFilterExamsLabel', text.portalFilterExams);
    setText('portalProjectsEyebrow', text.portalProjectsEyebrow);
    setText('portalProjectsTitle', text.portalProjectsTitle);
    setText('portalProjectsSearchLabel', text.portalSearchLabel);
    setText('portalLearningNoteTitle', text.portalLearningNoteTitle);
    renderPortalLearningNote(text);
    setText('portalLoginRequiredTitle', text.portalLoginRequiredTitle);
    setText('portalLoginRequiredMessage', text.portalLoginRequiredMessage);
    setText('portalLoginRequiredCancelButton', text.portalLoginRequiredCancel);
    setText('portalLoginRequiredLoginButton', text.portalLoginRequiredLogin);
    setText('portalCostingEyebrow', text.portalCostingEyebrow);
    setText('portalCostingTitle', text.costing);
    setText('portalCostingOkButton', text.portalCostingOk);
    setText('portalEventsEyebrow', text.portalEventsEyebrow);
    setText('portalEventsTitle', text.portalEventsTitle);
    setText('portalEventsSearchLabel', text.portalSearchLabel);
    setText('portalEventsMessageColumn', text.portalEventsMessageColumn);
    setText('portalEventsDateColumn', text.portalEventsDateColumn);
    setText('portalEventsOkButton', text.portalEventsOk);
    setText('portalCatalogEyebrow', text.portalCatalogEyebrow);
    setText('portalCatalogTitle', text.portalCatalogTitle);
    setText('portalCatalogDescription', text.portalCatalogDescription);
    setText('portalCatalogSearchLabel', text.portalCatalogSearchLabel);
    setText('portalCatalogCloseButton', text.portalCatalogClose);
    setText('portalCatalogSummaryEyebrow', text.portalCatalogEyebrow);
    setText('portalCatalogSummaryCloseButton', text.portalCatalogClose);
    setText('footerBrand', text.footerBrand);
    setText('footerText', text.footerText);
    setText('aboutLink', text.about);

    const booksSearch = document.getElementById('portalBooksSearch');
    if (booksSearch) {
        booksSearch.placeholder = text.portalBooksSearchPlaceholder;
    }

    const projectsSearch = document.getElementById('portalProjectsSearch');
    if (projectsSearch) {
        projectsSearch.placeholder = text.portalProjectsSearchPlaceholder;
    }

    const eventsSearch = document.getElementById('portalEventsSearch');
    if (eventsSearch) {
        eventsSearch.placeholder = text.portalEventsSearchPlaceholder;
    }

    const catalogSearch = document.getElementById('portalCatalogSearch');
    if (catalogSearch) {
        catalogSearch.placeholder = text.portalCatalogSearchPlaceholder;
    }

    const grid = document.getElementById('moduleGrid');
    if (grid) {
        grid.setAttribute('aria-label', text.moduleGridLabel);
    }
}

function populateModuleFilter(text) {
    const filter = document.getElementById('moduleFilter');
    if (!filter) {
        return;
    }

    const options = [
        ['all', text.moduleFilterAll],
        ['generator', getPortalGroupLabel('generator', text)],
        ['editor', getPortalGroupLabel('editor', text)],
        ['reading', getPortalGroupLabel('reading', text)],
        ['settings', getPortalGroupLabel('settings', text)]
    ];

    clearElement(filter);
    options.forEach(([value, label]) => {
        const option = document.createElement('option');
        option.value = value;
        option.textContent = label;
        filter.appendChild(option);
    });

    filter.value = 'all';
}

function renderModuleGrid(text, selectedGroup = 'all') {
    const grid = document.getElementById('moduleGrid');
    if (!grid) {
        return;
    }

    clearElement(grid);
    portalModules
        .filter((moduleInfo) => selectedGroup === 'all' || moduleInfo.group === selectedGroup)
        .slice()
        .sort((left, right) => {
            return String(text[left.titleKey] || '').localeCompare(String(text[right.titleKey] || ''), undefined, {
                sensitivity: 'base'
            });
        })
        .forEach((moduleInfo) => grid.appendChild(createModuleCard(moduleInfo, text)));
}

function createModuleCard(moduleInfo, text) {
    const moduleText = {
        title: text[moduleInfo.titleKey],
        description: text[moduleInfo.descriptionKey]
    };
    const groupLabel = getPortalGroupLabel(moduleInfo.group, text);
    const groupColor = portalGroupColors[moduleInfo.group];
    const card = document.createElement('a');
    card.className = 'module-card';
    card.href = moduleInfo.href;
    card.style.setProperty('--module-color', groupColor);
    card.setAttribute('aria-label', `${moduleText.title}. ${moduleText.description}`);
    card.addEventListener('click', (event) => guardPortalModuleNavigation(event, text));

    const iconWrap = document.createElement('span');
    iconWrap.className = 'module-icon';

    const icon = document.createElement('span');
    icon.className = 'module-icon-mask';
    icon.style.maskImage = `url("${moduleInfo.icon}")`;
    icon.style.webkitMaskImage = `url("${moduleInfo.icon}")`;
    iconWrap.appendChild(icon);

    const content = document.createElement('div');

    const title = document.createElement('h2');
    title.textContent = moduleText.title;

    const family = document.createElement('p');
    family.className = 'module-family';
    family.textContent = groupLabel;

    const description = document.createElement('p');
    description.className = 'module-description';
    description.textContent = moduleText.description;

    content.appendChild(title);
    content.appendChild(family);
    content.appendChild(description);

    card.appendChild(iconWrap);
    card.appendChild(content);

    return card;
}

function getPortalFetchHeaders() {
    return {
        'Content-Type': 'application/json',
        'language': getStoredPortalLanguage()
    };
}

async function fetchPortalCollection(url, accessToken) {
    const response = await fetch(url, {
        method: 'GET',
        headers: getPortalFetchHeaders(accessToken)
    });

    if (!response.ok) {
        throw createPortalHttpError(response);
    }

    return await response.json();
}

async function searchPortalCatalog(searchRequest, accessToken) {
    const response = await fetch('/Catalog/search', {
        method: 'POST',
        headers: getPortalFetchHeaders(accessToken),
        body: JSON.stringify(searchRequest)
    });

    const responseText = await response.text();

    if (!response.ok) {
        throw createPortalHttpError(response, responseText);
    }

    return responseText ? JSON.parse(responseText) : { books: [], exams: [] };
}

function getPortalCollectionContentKey(kind, identifier) {
    const contentKind = kind === 'exam' ? 'exam' : 'book';
    const contentId = String(identifier || '').trim().toLocaleLowerCase();
    return contentId ? `${contentKind}:${contentId}` : '';
}

function isPortalContentInCollection(kind, identifier) {
    const key = getPortalCollectionContentKey(kind, identifier);
    return Boolean(key && portalCollectionContentKeys.has(key));
}

function updatePortalCollectionContentKeys(items) {
    portalCollectionContentKeys = new Set();

    items.forEach((item) => {
        const contentId = item.bid || item.eid || '';
        const key = getPortalCollectionContentKey(item.portalKind, contentId);
        if (key) {
            portalCollectionContentKeys.add(key);
        }
    });
}

async function linkPortalCatalogContent(kind, identifier, accessToken) {
    const contentId = encodeURIComponent(identifier || '');
    const url = kind === 'exam'
        ? `/collection/exam/${contentId}/link`
        : `/collection/book/${contentId}/link`;
    const response = await fetch(url, {
        method: 'POST',
        headers: getPortalFetchHeaders(accessToken)
    });

    if (!response.ok) {
        throw createPortalHttpError(response);
    }
}

function formatPortalDate(value, language) {
    if (!value) {
        return '';
    }

    const date = new Date(value);
    if (Number.isNaN(date.getTime())) {
        return '';
    }

    const locale = language === 'fr' ? 'fr-CA' : 'en-CA';
    return date.toLocaleDateString(locale, { month: 'long', year: 'numeric' });
}

function getPortalItems(collection) {
    return Array.isArray(collection?.items) ? collection.items : [];
}

function normalizePortalSearchText(value) {
    return String(value || '')
        .normalize('NFD')
        .replace(/[\u0300-\u036f]/g, '')
        .toLowerCase()
        .trim();
}

function setPortalListStatus(id, value, state = '') {
    const element = document.getElementById(id);
    if (!element) {
        return;
    }

    element.textContent = value;
    element.dataset.state = state;
}

function renderPortalListMessage(listId, message) {
    const list = document.getElementById(listId);
    if (!list) {
        return;
    }

    clearElement(list);

    const empty = document.createElement('div');
    empty.className = 'portal-list-message';
    empty.textContent = message;
    list.appendChild(empty);
}

function setPortalCatalogStatus(value, state = '') {
    setPortalListStatus('portalCatalogStatus', value, state);
}

function renderPortalCatalogMessage(message, state = '') {
    const results = document.getElementById('portalCatalogResults');
    if (!results) {
        return;
    }

    clearElement(results);

    const item = document.createElement('div');
    item.className = 'portal-catalog-message';
    item.dataset.state = state;
    item.textContent = message;
    results.appendChild(item);
}

function openPortalCatalogSummaryDialog(title, summary, text) {
    const dialog = document.getElementById('portalCatalogSummaryDialog');
    const titleElement = document.getElementById('portalCatalogSummaryTitle');
    const content = document.getElementById('portalCatalogSummaryContent');
    const closeButton = document.getElementById('portalCatalogSummaryCloseButton');
    if (!dialog || !content) {
        return;
    }

    portalCatalogSummaryLastFocus = document.activeElement;
    if (titleElement) {
        titleElement.textContent = title || text.portalUntitledBook;
    }

    clearElement(content);

    const summaryText = document.createElement('p');
    summaryText.textContent = summary;
    content.appendChild(summaryText);

    dialog.hidden = false;

    if (closeButton) {
        closeButton.focus();
    }
}

function closePortalCatalogSummaryDialog() {
    const dialog = document.getElementById('portalCatalogSummaryDialog');
    if (!dialog || dialog.hidden) {
        return;
    }

    dialog.hidden = true;

    if (portalCatalogSummaryLastFocus && typeof portalCatalogSummaryLastFocus.focus === 'function') {
        portalCatalogSummaryLastFocus.focus();
    }

    portalCatalogSummaryLastFocus = null;
}

function createPortalCatalogResultActions(kind, identifier, text, language) {
    const actions = document.createElement('div');
    actions.className = 'portal-catalog-result-actions';

    const linkButton = document.createElement('button');
    linkButton.className = 'portal-catalog-link-button';
    linkButton.type = 'button';
    linkButton.textContent = text.portalCatalogAddToCollection;
    linkButton.addEventListener('click', (event) => {
        handlePortalCatalogLinkAction(event, kind, identifier, text, language);
    });
    actions.appendChild(linkButton);

    return actions;
}

function updatePortalCatalogCollectionActions() {
    const results = document.getElementById('portalCatalogResults');
    if (!results) {
        return;
    }

    const { language, text } = getPortalText();

    results.querySelectorAll('.portal-catalog-result').forEach((result) => {
        const kind = result.dataset.kind;
        const contentId = result.dataset.contentId;
        const actions = result.querySelector('.portal-catalog-result-actions');

        if (isPortalContentInCollection(kind, contentId)) {
            actions?.remove();
            return;
        }

        if (contentId && !actions) {
            result.appendChild(createPortalCatalogResultActions(kind, contentId, text, language));
        }
    });
}

async function refreshPortalBookExamCollection(accessToken, text, language) {
    if (!accessToken) {
        clearPortalCollections();
        return;
    }

    setPortalLibraryVisible(true);
    setPortalListStatus('portalBooksStatus', text.portalLoading, 'loading');
    renderPortalListMessage('portalBooksList', text.portalLoadingBooks);

    const [booksResult, examsResult] = await Promise.allSettled([
        fetchPortalCollection('/collection/books', accessToken),
        fetchPortalCollection('/collection/exams', accessToken)
    ]);

    if (booksResult.status === 'fulfilled' || examsResult.status === 'fulfilled') {
        if (booksResult.status !== 'fulfilled') {
            console.warn(booksResult.reason);
        }

        if (examsResult.status !== 'fulfilled') {
            console.warn(examsResult.reason);
        }

        renderPortalBooks(
            booksResult.status === 'fulfilled' ? booksResult.value : null,
            text,
            language,
            examsResult.status === 'fulfilled' ? examsResult.value : null);
        return;
    }

    console.warn(booksResult.reason);
    console.warn(examsResult.reason);
    setPortalListStatus('portalBooksStatus', text.portalFailedStatus, 'error');
    renderPortalListMessage('portalBooksList', text.portalBooksFailed);
}

async function handlePortalCatalogLinkAction(event, kind, identifier, text, language) {
    event.preventDefault();
    event.stopPropagation();

    const accessToken = getPortalAccessToken();
    if (!accessToken) {
        setPortalCatalogStatus(text.portalFailedStatus, 'error');
        return;
    }

    const button = event.currentTarget;
    const originalText = button.textContent;
    button.disabled = true;
    button.setAttribute('aria-busy', 'true');
    button.textContent = text.portalCatalogAddingToCollection;

    try {
        await linkPortalCatalogContent(kind, identifier, accessToken);
        button.textContent = text.portalCatalogAddedToCollection;
        button.removeAttribute('aria-busy');
        setPortalCatalogStatus(text.portalCatalogAddedToCollectionStatus, 'loaded');
        await refreshPortalBookExamCollection(accessToken, text, language);
    } catch (error) {
        console.warn(error);
        if (error.status === 423) {
            button.disabled = false;
            button.removeAttribute('aria-busy');
            button.textContent = originalText;
            return;
        }
        if (error.status === 409) {
            const key = getPortalCollectionContentKey(kind, identifier);
            if (key) {
                portalCollectionContentKeys.add(key);
            }
            updatePortalCatalogCollectionActions();
        }
        button.disabled = false;
        button.removeAttribute('aria-busy');
        button.textContent = originalText;
        setPortalCatalogStatus(
            error.status === 409 ? text.portalCatalogAlreadyInCollection : text.portalCatalogAddToCollectionFailed,
            'error');
    }
}

function createPortalCatalogResultItem(item, kind, text, language) {
    const result = document.createElement('article');
    result.className = 'portal-catalog-result';
    result.dataset.kind = kind;
    const resultTitle = item.title || (kind === 'exam' ? text.portalUntitledExam : text.portalUntitledBook);
    const identifierLabel = kind === 'exam' ? 'EID' : 'BID';
    const identifierValue = kind === 'exam' ? (item.eid || item.bid) : item.bid;
    result.dataset.contentId = identifierValue || '';

    const titleRow = document.createElement('div');
    titleRow.className = 'portal-catalog-result-title-row';
    const title = document.createElement('h3');
    const icon = document.createElement('span');
    icon.className = 'portal-item-title-icon';
    icon.setAttribute('aria-hidden', 'true');
    icon.appendChild(kind === 'exam' ? createPortalExamIcon() : createPortalReadIcon());
    title.appendChild(icon);
    title.appendChild(document.createTextNode(resultTitle));
    titleRow.appendChild(title);

    if (identifierValue) {
        const copyButton = document.createElement('button');
        copyButton.className = 'portal-catalog-copy-id-button';
        copyButton.type = 'button';
        copyButton.title = text.portalCatalogCopyId.replace('{id}', identifierLabel);
        copyButton.setAttribute('aria-label', text.portalCatalogCopyId.replace('{id}', identifierLabel));
        const copyLabel = document.createElement('span');
        copyLabel.className = 'portal-catalog-copy-id-label';
        copyLabel.textContent = identifierLabel;
        copyButton.appendChild(copyLabel);
        copyButton.appendChild(createPortalCopyIcon());
        copyButton.addEventListener('click', () => copyPortalCatalogIdentifier(identifierValue, identifierLabel, text));
        titleRow.appendChild(copyButton);
    }

    const meta = document.createElement('p');
    meta.className = 'portal-catalog-result-meta';
    meta.textContent = [
        kind === 'exam' ? text.portalExamType : text.portalBookType,
        formatPortalDate(item.date || item.created, language)
    ].filter(Boolean).join(' | ');

    result.appendChild(titleRow);
    result.appendChild(meta);

    if (Array.isArray(item.matchReasons) && item.matchReasons.length > 0) {
        const reasons = document.createElement('p');
        reasons.className = 'portal-catalog-result-reasons';
        reasons.textContent = `Match: ${item.matchReasons.join(', ')}`;
        result.appendChild(reasons);
    }

    if (kind === 'book' && item.summary) {
        const summary = document.createElement('p');
        summary.className = 'portal-catalog-result-summary';
        summary.textContent = item.summary;
        result.appendChild(summary);

        const summaryButton = document.createElement('button');
        summaryButton.className = 'portal-catalog-summary-button';
        summaryButton.type = 'button';
        summaryButton.textContent = text.portalCatalogShowSummary;
        summaryButton.addEventListener('click', () => openPortalCatalogSummaryDialog(resultTitle, item.summary, text));
        result.appendChild(summaryButton);
    }

    if (kind === 'book' && Array.isArray(item.tags) && item.tags.length > 0) {
        const tags = document.createElement('p');
        tags.className = 'portal-catalog-result-tags';
        tags.textContent = item.tags.map(tag => `#${tag}`).join(' ');
        result.appendChild(tags);
    }

    if (identifierValue && !isPortalContentInCollection(kind, identifierValue)) {
        result.appendChild(createPortalCatalogResultActions(kind, identifierValue, text, language));
    }

    return result;
}

function getMixedPortalCatalogResults(books, exams) {
    const mixed = [];
    const maxLength = Math.max(books.length, exams.length);

    for (let index = 0; index < maxLength; index += 1) {
        if (books[index]) {
            mixed.push({ item: books[index], kind: 'book' });
        }

        if (exams[index]) {
            mixed.push({ item: exams[index], kind: 'exam' });
        }
    }

    return mixed;
}

function renderPortalCatalogResults(response, text, language) {
    const results = document.getElementById('portalCatalogResults');
    if (!results) {
        return;
    }

    clearElement(results);

    const items = Array.isArray(response?.items) ? response.items : [];
    const books = items.filter(item => item.kind === 'book').map(item => ({ ...(item.value || item), matchReasons: item.matchReasons || [] }));
    const exams = items.filter(item => item.kind === 'exam').map(item => ({ ...(item.value || item), matchReasons: item.matchReasons || [] }));
    const total = books.length + exams.length;

    setPortalCatalogStatus(text.portalCatalogResultCount.replace('{count}', total), 'loaded');

    if (total === 0) {
        renderPortalCatalogMessage(text.portalCatalogEmpty);
        return;
    }

    getMixedPortalCatalogResults(books, exams).forEach(({ item, kind }) => {
        results.appendChild(createPortalCatalogResultItem(item, kind, text, language));
    });

    applyPortalCatalogKindFilter();
}

function createPortalSvgIcon(paths) {
    const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
    svg.setAttribute('viewBox', '0 0 24 24');
    svg.setAttribute('aria-hidden', 'true');
    svg.setAttribute('focusable', 'false');

    paths.forEach((attributes) => {
        const path = document.createElementNS('http://www.w3.org/2000/svg', 'path');
        Object.entries(attributes).forEach(([name, value]) => path.setAttribute(name, value));
        svg.appendChild(path);
    });

    return svg;
}

function createPortalReadIcon() {
    return createPortalSvgIcon([
        { d: 'M4 5.5c1.6-.8 3.4-.8 5.2 0 1 .5 1.8 1.2 2.8 2.1v11c-1-.9-1.8-1.6-2.8-2.1-1.8-.8-3.6-.8-5.2 0z' },
        { d: 'M20 5.5c-1.6-.8-3.4-.8-5.2 0-1 .5-1.8 1.2-2.8 2.1v11c1-.9 1.8-1.6 2.8-2.1 1.8-.8 3.6-.8 5.2 0z' }
    ]);
}

function createPortalExamIcon() {
    return createPortalSvgIcon([
        { d: 'M7 3.5h8l3 3V20.5H7z' },
        { d: 'M15 3.5v3h3' },
        { d: 'M9.5 9.5h5' },
        { d: 'M9.5 13h5' },
        { d: 'M9.5 16.5h3' }
    ]);
}

function createPortalCopyIcon() {
    return createPortalSvgIcon([
        { d: 'M8 8h10v12H8z' },
        { d: 'M6 16H4V4h12v2' }
    ]);
}

function createPortalPublishIcon(isPublished) {
    return createPortalSvgIcon(isPublished
        ? [
            { d: 'M12 5v12' },
            { d: 'M7 12l5 5 5-5' },
            { d: 'M5 19h14' }
        ]
        : [
            { d: 'M12 17V5' },
            { d: 'M7 10l5-5 5 5' },
            { d: 'M5 19h14' }
        ]);
}

async function copyPortalCatalogIdentifier(identifier, label, text) {
    const value = String(identifier || '').trim();
    if (!value) {
        return;
    }

    try {
        if (navigator.clipboard?.writeText) {
            await navigator.clipboard.writeText(value);
        } else {
            fallbackCopyPortalText(value);
        }

        setPortalCatalogStatus(text.portalCatalogIdCopied.replace('{id}', label), 'loaded');
    } catch {
        try {
            fallbackCopyPortalText(value);
            setPortalCatalogStatus(text.portalCatalogIdCopied.replace('{id}', label), 'loaded');
        } catch {
            setPortalCatalogStatus(text.portalCatalogCopyFailed, 'error');
        }
    }
}

function fallbackCopyPortalText(text) {
    const textArea = document.createElement('textarea');
    textArea.value = text;
    textArea.setAttribute('readonly', '');
    textArea.style.position = 'fixed';
    textArea.style.top = '-9999px';
    textArea.style.left = '-9999px';
    textArea.style.opacity = '0';
    document.body.appendChild(textArea);

    try {
        textArea.focus({ preventScroll: true });
        textArea.select();
        textArea.setSelectionRange(0, text.length);
        if (typeof document.execCommand !== 'function' || !document.execCommand('copy')) {
            throw new Error('Copy failed');
        }
    } finally {
        textArea.remove();
    }
}

function appendPortalActionIcon(icon, action) {
    if (action.icon === 'read') {
        icon.appendChild(createPortalReadIcon());
        return;
    }

    if (action.icon === 'publish') {
        icon.appendChild(createPortalPublishIcon(false));
        return;
    }

    if (action.icon === 'unpublish') {
        icon.appendChild(createPortalPublishIcon(true));
        return;
    }

    icon.textContent = action.symbol || action.label;
}

function createPortalAction(action) {
    const element = action.href ? document.createElement('a') : document.createElement('button');
    element.className = 'portal-item-action';
    element.setAttribute('aria-label', action.label);
    element.title = action.label;

    if (action.href) {
        element.href = action.href;
    } else {
        element.type = 'button';
    }

    if (action.kind) {
        element.dataset.kind = action.kind;
    }

    if (action.contentId) {
        element.dataset.contentId = action.contentId;
    }

    const icon = document.createElement('span');
    icon.className = 'portal-item-action-icon';
    icon.setAttribute('aria-hidden', 'true');
    appendPortalActionIcon(icon, action);
    element.appendChild(icon);

    if (typeof action.onClick === 'function') {
        element.addEventListener('click', action.onClick);
    }

    return element;
}

function closePortalActionMenus(exceptMenu = null) {
    document.querySelectorAll('.portal-item-action-menu:not([hidden])').forEach((menu) => {
        if (menu === exceptMenu) {
            return;
        }

        menu.hidden = true;
        menu.setAttribute('aria-hidden', 'true');
        menu.style.left = '';
        menu.style.position = '';
        menu.style.right = '';
        menu.style.top = '';
        const trigger = menu.closest('.portal-item-actions-mobile')?.querySelector('.portal-item-action-menu-button');
        if (trigger) {
            trigger.setAttribute('aria-expanded', 'false');
        }
    });
}

function positionPortalActionMenu(menu, trigger) {
    const viewportGap = 12;
    const triggerRect = trigger.getBoundingClientRect();

    menu.style.position = 'fixed';
    menu.style.right = 'auto';
    menu.style.left = '0px';
    menu.style.top = '0px';

    const menuRect = menu.getBoundingClientRect();
    const left = Math.min(
        window.innerWidth - menuRect.width - viewportGap,
        Math.max(viewportGap, triggerRect.right - menuRect.width)
    );
    const opensBelow = triggerRect.bottom + 8 + menuRect.height <= window.innerHeight - viewportGap;
    const top = opensBelow
        ? triggerRect.bottom + 8
        : Math.max(viewportGap, triggerRect.top - menuRect.height - 8);

    menu.style.left = `${left}px`;
    menu.style.top = `${top}px`;
}

function bindPortalActionMenus() {
    if (document.body.dataset.portalActionMenusBound === 'true') {
        return;
    }

    document.body.dataset.portalActionMenusBound = 'true';
    document.addEventListener('click', (event) => {
        if (!event.target?.closest?.('.portal-item-actions-mobile')) {
            closePortalActionMenus();
        }
    });

    document.addEventListener('keydown', (event) => {
        if (event.key === 'Escape') {
            closePortalActionMenus();
        }
    });

    window.addEventListener('resize', () => closePortalActionMenus());
    window.addEventListener('scroll', () => closePortalActionMenus(), true);
}

function createPortalMenuAction(action) {
    const element = createPortalAction(action);
    element.classList.add('portal-item-menu-action');

    const label = document.createElement('span');
    label.className = 'portal-item-menu-action-label';
    label.textContent = action.label;
    element.appendChild(label);

    element.addEventListener('click', () => closePortalActionMenus());
    return element;
}

function createPortalMobileActions(actions, portalKind) {
    if (!['book', 'exam', 'project'].includes(portalKind) || actions.length === 0) {
        return null;
    }

    const text = getPortalText().text;
    const wrapper = document.createElement('div');
    wrapper.className = 'portal-item-actions-mobile';

    const menuButton = document.createElement('button');
    menuButton.className = 'portal-item-action portal-item-action-menu-button';
    menuButton.type = 'button';
    menuButton.title = text.portalMoreActions;
    menuButton.setAttribute('aria-label', text.portalMoreActions);
    menuButton.setAttribute('aria-haspopup', 'true');
    menuButton.setAttribute('aria-expanded', 'false');

    const menuIcon = document.createElement('span');
    menuIcon.className = 'portal-item-action-icon';
    menuIcon.setAttribute('aria-hidden', 'true');
    menuIcon.textContent = '⋯';
    menuButton.appendChild(menuIcon);
    wrapper.appendChild(menuButton);

    const menu = document.createElement('div');
    menu.className = 'portal-item-action-menu';
    menu.hidden = true;
    menu.setAttribute('aria-hidden', 'true');

    actions.forEach((action) => menu.appendChild(createPortalMenuAction(action)));

    wrapper.appendChild(menu);

    menuButton.addEventListener('click', (event) => {
        event.preventDefault();
        event.stopPropagation();

        const shouldOpen = menu.hidden;
        closePortalActionMenus(menu);
        menu.hidden = !shouldOpen;
        menu.setAttribute('aria-hidden', shouldOpen ? 'false' : 'true');
        menuButton.setAttribute('aria-expanded', shouldOpen ? 'true' : 'false');

        if (shouldOpen) {
            positionPortalActionMenu(menu, menuButton);
        }
    });

    return wrapper;
}

async function deletePortalItem(url, accessToken) {
    const response = await fetch(url, {
        method: 'DELETE',
        headers: getPortalFetchHeaders(accessToken)
    });

    if (!response.ok) {
        throw createPortalHttpError(response);
    }
}

async function updatePortalPublishState(bid, isPublished, accessToken) {
    const response = await fetch('/Indexer', {
        method: isPublished ? 'DELETE' : 'POST',
        headers: getPortalFetchHeaders(accessToken),
        body: JSON.stringify({ bid })
    });

    if (!response.ok) {
        throw createPortalHttpError(response);
    }
}

function closePortalDeleteConfirmDialog(dialog, resolve, value) {
    if (!dialog) {
        resolve(value);
        return;
    }

    dialog.remove();
    portalDeleteConfirmIsOpen = false;

    if (portalDeleteConfirmLastFocus && typeof portalDeleteConfirmLastFocus.focus === 'function') {
        portalDeleteConfirmLastFocus.focus();
    }

    portalDeleteConfirmLastFocus = null;
    resolve(value);
}

function confirmPortalDelete(options) {
    if (portalDeleteConfirmIsOpen) {
        return Promise.resolve(false);
    }

    const text = getPortalText().text;
    portalDeleteConfirmIsOpen = true;

    return new Promise((resolve) => {
        const dialog = document.createElement('div');
        dialog.className = 'portal-delete-confirm-dialog';

        const backdrop = document.createElement('div');
        backdrop.className = 'portal-event-backdrop';
        backdrop.dataset.deleteConfirmClose = 'true';
        dialog.appendChild(backdrop);

        const windowElement = document.createElement('section');
        windowElement.className = 'portal-delete-confirm-window';
        windowElement.setAttribute('role', 'dialog');
        windowElement.setAttribute('aria-modal', 'true');
        windowElement.setAttribute('aria-labelledby', 'portalDeleteConfirmTitle');
        windowElement.setAttribute('aria-describedby', 'portalDeleteConfirmMessage');

        const header = document.createElement('header');
        header.className = 'portal-event-header';

        const title = document.createElement('h2');
        title.id = 'portalDeleteConfirmTitle';
        title.textContent = options.confirmTitle || text.portalDeleteConfirmTitle;
        header.appendChild(title);
        windowElement.appendChild(header);

        const content = document.createElement('div');
        content.className = 'portal-delete-confirm-content';

        const message = document.createElement('p');
        message.id = 'portalDeleteConfirmMessage';
        message.textContent = options.confirmMessage;
        content.appendChild(message);

        let confirmationInput = null;
        const confirmationWord = options.confirmationWord || '';
        if (confirmationWord) {
            const wordPrompt = document.createElement('p');
            wordPrompt.className = 'portal-delete-confirm-word-prompt';
            wordPrompt.textContent = text.portalDeleteConfirmWordPrompt.replace('{word}', confirmationWord);
            content.appendChild(wordPrompt);

            const inputLabel = document.createElement('label');
            inputLabel.className = 'portal-delete-confirm-input-label';
            inputLabel.textContent = text.portalDeleteConfirmWordInputLabel;

            confirmationInput = document.createElement('input');
            confirmationInput.className = 'portal-delete-confirm-input';
            confirmationInput.type = 'text';
            confirmationInput.autocomplete = 'off';
            confirmationInput.spellcheck = false;
            confirmationInput.setAttribute('aria-label', text.portalDeleteConfirmWordInputLabel);
            inputLabel.appendChild(confirmationInput);
            content.appendChild(inputLabel);
        }
        windowElement.appendChild(content);

        const actions = document.createElement('div');
        actions.className = 'portal-delete-confirm-actions';

        let cancelButton = null;
        if (options.hideCancel !== true) {
            cancelButton = document.createElement('button');
            cancelButton.className = 'portal-auth-secondary-button';
            cancelButton.type = 'button';
            cancelButton.textContent = text.portalDeleteConfirmCancel;
            actions.appendChild(cancelButton);
        }

        const confirmButton = document.createElement('button');
        confirmButton.className = options.confirmButtonClass || 'portal-delete-confirm-button';
        confirmButton.type = 'button';
        confirmButton.textContent = options.confirmButtonText || text.portalDeleteConfirmConfirm;
        if (confirmationInput) {
            confirmButton.disabled = true;
        }
        actions.appendChild(confirmButton);
        windowElement.appendChild(actions);
        dialog.appendChild(windowElement);

        const close = (value) => closePortalDeleteConfirmDialog(dialog, resolve, value);
        const handleKeyDown = (event) => {
            if (event.key !== 'Escape') {
                return;
            }

            event.preventDefault();
            document.removeEventListener('keydown', handleKeyDown);
            close(false);
        };

        if (cancelButton) {
            cancelButton.addEventListener('click', () => {
                document.removeEventListener('keydown', handleKeyDown);
                close(false);
            });
        }

        if (confirmationInput) {
            const updateConfirmButtonState = () => {
                confirmButton.disabled = confirmationInput.value.trim().toLocaleLowerCase() !== confirmationWord.toLocaleLowerCase();
            };

            confirmationInput.addEventListener('input', updateConfirmButtonState);
            confirmationInput.addEventListener('keydown', (event) => {
                if (event.key !== 'Enter' || confirmButton.disabled) {
                    return;
                }

                event.preventDefault();
                confirmButton.click();
            });
            updateConfirmButtonState();
        }

        confirmButton.addEventListener('click', () => {
            if (confirmButton.disabled) {
                return;
            }

            document.removeEventListener('keydown', handleKeyDown);
            close(true);
        });

        dialog.addEventListener('click', (event) => {
            if (event.target?.dataset?.deleteConfirmClose === 'true') {
                document.removeEventListener('keydown', handleKeyDown);
                close(false);
            }
        });

        portalDeleteConfirmLastFocus = document.activeElement;
        document.body.appendChild(dialog);
        document.addEventListener('keydown', handleKeyDown);
        (confirmationInput || confirmButton).focus();
    });
}

function createPortalListItem(options) {
    const item = document.createElement('article');
    item.className = 'portal-list-item';
    item.dataset.portalKind = options.portalKind || '';
    item.dataset.contentId = options.contentId || '';
    item.dataset.isPublished = options.isPublished === true ? 'true' : 'false';
    item.dataset.isCatalogLinked = options.isCatalogLinked === true ? 'true' : 'false';
    item.dataset.searchText = normalizePortalSearchText(options.searchText || [
        options.title,
        options.meta,
        options.detail
    ].filter(Boolean).join(' '));

    const content = document.createElement('div');
    content.className = 'portal-list-item-content';

    const title = document.createElement('h3');
    if (options.titleIcon) {
        const titleIcon = document.createElement('span');
        titleIcon.className = 'portal-item-title-icon';
        titleIcon.setAttribute('aria-label', options.titleIconLabel || '');
        titleIcon.setAttribute('role', 'img');
        titleIcon.appendChild(options.titleIcon === 'exam' ? createPortalExamIcon() : createPortalReadIcon());
        title.appendChild(titleIcon);
        title.appendChild(document.createTextNode(options.title));
    } else {
        title.textContent = options.title;
    }
    content.appendChild(title);

    if (options.status) {
        const status = document.createElement('span');
        status.className = 'portal-item-status';
        status.dataset.state = options.status.state || '';
        status.textContent = options.status.label;
        content.appendChild(status);
    }

    if (options.meta) {
        const meta = document.createElement('p');
        meta.className = 'portal-item-meta';
        meta.textContent = options.meta;
        content.appendChild(meta);
    }

    if (options.detail) {
        const detail = document.createElement('p');
        detail.className = 'portal-item-detail';
        detail.textContent = options.detail;
        content.appendChild(detail);
    }

    const actions = document.createElement('div');
    actions.className = 'portal-item-actions portal-item-actions-desktop';
    options.actions.forEach((action) => {
        actions.appendChild(createPortalAction(action));
    });

    item.appendChild(content);
    item.appendChild(actions);

    const mobileActions = createPortalMobileActions(options.actions, options.portalKind);
    if (mobileActions) {
        item.appendChild(mobileActions);
    }

    return item;
}

function updatePortalListItemPublishState(item, nextIsPublished, nextAction, options) {
    item.dataset.isPublished = nextIsPublished ? 'true' : 'false';

    item.querySelectorAll('.portal-item-action').forEach((actionButton) => {
        const isMatchingPublishAction = actionButton.dataset.contentId === options.contentId
            && (actionButton.dataset.kind === 'publish' || actionButton.dataset.kind === 'unpublish');

        if (!isMatchingPublishAction) {
            return;
        }

        const replacement = actionButton.classList.contains('portal-item-menu-action')
            ? createPortalMenuAction(nextAction)
            : createPortalAction(nextAction);
        actionButton.replaceWith(replacement);
    });

    const status = item.querySelector('.portal-item-status');
    if (status) {
        status.dataset.state = nextIsPublished ? 'published' : 'unpublished';
        status.textContent = nextIsPublished ? options.publishedStatusLabel : options.unpublishedStatusLabel;
    }
}

function getPortalCollectionKindFilters() {
    const bookFilter = document.getElementById('portalFilterBooks');
    const examFilter = document.getElementById('portalFilterExams');

    return {
        book: !bookFilter || bookFilter.checked,
        exam: !examFilter || examFilter.checked
    };
}

function removePortalListItem(button, listId, statusId, inputId) {
    const item = button.closest('.portal-list-item');
    if (!item) {
        return;
    }

    item.remove();
    applyPortalListFilter(listId, inputId, statusId);
}

function createPortalPublishAction(contentId, isPublished, options) {
    return {
        label: isPublished ? options.unpublishLabel : options.publishLabel,
        icon: isPublished ? 'unpublish' : 'publish',
        kind: isPublished ? 'unpublish' : 'publish',
        contentId,
        onClick: (event) => handlePortalPublishAction(event, {
            contentId,
            isPublished,
            publishLabel: options.publishLabel,
            unpublishLabel: options.unpublishLabel,
            publishConfirmTitle: options.publishConfirmTitle,
            unpublishConfirmTitle: options.unpublishConfirmTitle,
            publishConfirmButtonText: options.publishConfirmButtonText,
            unpublishConfirmButtonText: options.unpublishConfirmButtonText,
            unpublishConfirmationWord: options.unpublishConfirmationWord,
            publishedStatusLabel: options.publishedStatusLabel,
            unpublishedStatusLabel: options.unpublishedStatusLabel,
            publishConfirmMessage: options.publishConfirmMessage,
            unpublishConfirmMessage: options.unpublishConfirmMessage,
            publishFailedMessage: options.publishFailedMessage,
            unpublishFailedMessage: options.unpublishFailedMessage
        })
    };
}

async function handlePortalPublishAction(event, options) {
    event.preventDefault();
    event.stopPropagation();

    const accessToken = getPortalAccessToken();
    if (!accessToken) {
        return;
    }

    const button = event.currentTarget;
    const confirmMessage = options.isPublished ? options.unpublishConfirmMessage : options.publishConfirmMessage;
    const confirmed = await confirmPortalDelete({
        confirmTitle: options.isPublished ? options.unpublishConfirmTitle : options.publishConfirmTitle,
        confirmButtonText: options.isPublished ? options.unpublishConfirmButtonText : options.publishConfirmButtonText,
        confirmMessage,
        confirmationWord: options.isPublished ? options.unpublishConfirmationWord : ''
    });
    if (!confirmed) {
        return;
    }

    button.disabled = true;
    button.setAttribute('aria-busy', 'true');

    try {
        await updatePortalPublishState(options.contentId, options.isPublished, accessToken);
        const nextIsPublished = !options.isPublished;
        const nextAction = createPortalPublishAction(options.contentId, !options.isPublished, {
            publishLabel: options.publishLabel,
            unpublishLabel: options.unpublishLabel,
            publishConfirmTitle: options.publishConfirmTitle,
            unpublishConfirmTitle: options.unpublishConfirmTitle,
            publishConfirmButtonText: options.publishConfirmButtonText,
            unpublishConfirmButtonText: options.unpublishConfirmButtonText,
            unpublishConfirmationWord: options.unpublishConfirmationWord,
            publishedStatusLabel: options.publishedStatusLabel,
            unpublishedStatusLabel: options.unpublishedStatusLabel,
            publishConfirmMessage: options.publishConfirmMessage,
            unpublishConfirmMessage: options.unpublishConfirmMessage,
            publishFailedMessage: options.publishFailedMessage,
            unpublishFailedMessage: options.unpublishFailedMessage
        });

        const item = button.closest('.portal-list-item');
        if (item) {
            updatePortalListItemPublishState(item, nextIsPublished, nextAction, options);
        } else {
            button.replaceWith(createPortalAction(nextAction));
        }
    } catch (error) {
        console.warn(error);
        button.disabled = false;
        button.removeAttribute('aria-busy');
        if (error.status === 423) {
            return;
        }
        window.alert(options.isPublished ? options.unpublishFailedMessage : options.publishFailedMessage);
    }
}

async function handlePortalDeleteAction(event, options) {
    event.preventDefault();
    event.stopPropagation();

    const button = event.currentTarget;
    const { language, text } = getPortalText();
    const item = button.closest('.portal-list-item');
    const isPublished = item ? item.dataset.isPublished === 'true' : options.isPublished === true;
    const isCatalogLinked = item ? item.dataset.isCatalogLinked === 'true' : options.isCatalogLinked === true;
    const blockedMessage = options.blockDeleteWhenPublished === true && isPublished && !isCatalogLinked
        ? (options.blockedContentKind === 'exam'
            ? text.portalDeletePublishedExamBlocked
            : text.portalDeletePublishedBookBlocked).replace('{title}', options.blockedContentTitle || '')
        : options.blockedMessage;

    if (blockedMessage) {
        await confirmPortalDelete({
            confirmTitle: text.portalDeleteBlockedTitle,
            confirmMessage: blockedMessage,
            confirmButtonText: text.portalCatalogClose,
            confirmButtonClass: 'portal-auth-button',
            hideCancel: true
        });
        return;
    }

    const accessToken = getPortalAccessToken();
    if (!accessToken) {
        return;
    }

    const confirmed = await confirmPortalDelete(options);
    if (!confirmed) {
        return;
    }

    button.disabled = true;
    button.setAttribute('aria-busy', 'true');

    try {
        await deletePortalItem(options.url, accessToken);
        if (options.listId === 'portalBooksList') {
            await refreshPortalBookExamCollection(accessToken, text, language);
        } else {
            removePortalListItem(button, options.listId, options.statusId, options.inputId);
        }
    } catch (error) {
        console.warn(error);
        button.disabled = false;
        button.removeAttribute('aria-busy');
        if (error.status === 423) {
            return;
        }
        window.alert(options.failedMessage);
    }
}

function applyPortalListFilter(listId, inputId, statusId) {
    const list = document.getElementById(listId);
    const input = document.getElementById(inputId);
    if (!list || !input) {
        return;
    }

    const query = normalizePortalSearchText(input.value);
    const kindFilters = getPortalCollectionKindFilters();
    const useKindFilters = listId === 'portalBooksList';
    const items = Array.from(list.querySelectorAll('.portal-list-item'));
    let visibleCount = 0;

    items.forEach((item) => {
        const itemKind = item.dataset.portalKind || 'book';
        const kindVisible = !useKindFilters || (itemKind === 'exam' ? kindFilters.exam : kindFilters.book);
        const isVisible = kindVisible && (!query || item.dataset.searchText.includes(query));
        item.hidden = !isVisible;
        if (isVisible) {
            visibleCount++;
        }
    });

    const status = query ? `${visibleCount}/${items.length}` : `${items.length}`;
    setPortalListStatus(statusId, status, 'loaded');
}

function bindPortalListFilter(listId, inputId, statusId) {
    const input = document.getElementById(inputId);
    if (!input || input.dataset.filterBound === 'true') {
        return;
    }

    input.dataset.filterBound = 'true';
    input.addEventListener('input', () => applyPortalListFilter(listId, inputId, statusId));
}

function ensurePortalCollectionKindFilterSelection(changedInput) {
    const bookFilter = document.getElementById('portalFilterBooks');
    const examFilter = document.getElementById('portalFilterExams');

    if (!bookFilter || !examFilter || bookFilter.checked || examFilter.checked) {
        return;
    }

    const fallback = changedInput === bookFilter ? examFilter : bookFilter;
    fallback.checked = true;
}

function bindPortalCollectionKindFilters() {
    ['portalFilterBooks', 'portalFilterExams'].forEach((id) => {
        const input = document.getElementById(id);
        if (!input || input.dataset.filterBound === 'true') {
            return;
        }

        input.dataset.filterBound = 'true';
        input.addEventListener('change', () => {
            ensurePortalCollectionKindFilterSelection(input);
            applyPortalListFilter('portalBooksList', 'portalBooksSearch', 'portalBooksStatus');
        });
    });
}

function formatPortalCostingValue(value) {
    if (value === null || value === undefined || value === '') {
        return '';
    }

    return String(value);
}

function createPortalCostingField(label, value, helpText = '') {
    const wrapper = document.createElement('label');
    wrapper.className = 'portal-form-field';

    const labelText = document.createElement('span');
    labelText.textContent = label;
    wrapper.appendChild(labelText);

    const input = document.createElement('input');
    input.className = 'portal-costing-input';
    input.readOnly = true;
    input.type = 'text';
    input.value = formatPortalCostingValue(value);
    wrapper.appendChild(input);

    if (helpText) {
        const help = document.createElement('small');
        help.className = 'portal-finance-help';
        help.textContent = helpText;
        wrapper.appendChild(help);
    }

    return wrapper;
}

function renderPortalFinanceGroup(group, costing, text) {
    const fieldset = document.createElement('fieldset');
    fieldset.className = 'portal-finance-group';

    const legend = document.createElement('legend');
    legend.textContent = text[group.titleKey];
    fieldset.appendChild(legend);

    const grid = document.createElement('div');
    grid.className = 'portal-finance-grid';
    group.fields.forEach((fieldInfo) => {
        grid.appendChild(createPortalCostingField(
            text[fieldInfo.titleKey],
            costing?.[fieldInfo.name],
            fieldInfo.helpKey ? text[fieldInfo.helpKey] : ''
        ));
    });
    fieldset.appendChild(grid);

    return fieldset;
}

function getPortalCostingNumber(costing, name) {
    const value = Number(costing?.[name]);
    return Number.isFinite(value) ? value : 0;
}

function formatPortalCostingExampleValue(value) {
    const { language } = getPortalText();
    return new Intl.NumberFormat(language === 'fr' ? 'fr-CA' : 'en-CA', {
        maximumFractionDigits: 2
    }).format(value);
}

function createPortalCostingExample(title, formula) {
    const item = document.createElement('li');

    const titleNode = document.createElement('strong');
    titleNode.className = 'portal-costing-example-title';
    titleNode.textContent = title;
    item.appendChild(titleNode);

    const formulaNode = document.createElement('span');
    formulaNode.className = 'portal-costing-example-formula';
    formulaNode.textContent = formula;
    item.appendChild(formulaNode);

    return item;
}

function renderPortalCostingExamples(costing, text) {
    const section = document.createElement('section');
    section.className = 'portal-costing-examples';

    const title = document.createElement('h3');
    title.textContent = text.costingExamplesTitle;
    section.appendChild(title);

    const intro = document.createElement('p');
    intro.textContent = text.costingExamplesIntro;
    section.appendChild(intro);

    const amount = (value) => formatPortalCostingExampleValue(value);
    const cost = (name) => getPortalCostingNumber(costing, name);
    const charged = (value) => Math.ceil(Math.max(cost('minimum'), value));
    const sectionCount = 4;
    const chapterCount = 10;
    const verbosity = 3;
    const examChapters = 8;
    const examQuestions = 60;
    const examBlocks = Math.ceil(examQuestions / 25);
    const sectionTextTotal = sectionCount * cost('sectionText');
    const sectionAudioTotal = sectionCount * cost('sectionAudio');
    const sectionQuizTotal = sectionCount * cost('sectionQuiz');
    const chapterTextUnit = cost('chapterTextBase') + ((verbosity - 1) * cost('chapterTextLevel'));
    const chapterTextTotal = chapterCount * chapterTextUnit;
    const chapterAudioUnit = cost('chapterAudioBase') + ((verbosity - 1) * cost('chapterAudioLevel'));
    const chapterAudioTotal = chapterCount * chapterAudioUnit;
    const chapterImageTotal = chapterCount * cost('chapterImage');
    const bookSubtotal = cost('imageBook') + sectionTextTotal + sectionAudioTotal + sectionQuizTotal + chapterTextTotal + chapterAudioTotal + chapterImageTotal;
    const bookTotal = charged(bookSubtotal);
    const examChapterTotal = Math.ceil(cost('examChapter') * examChapters);
    const examBlockTotal = Math.ceil(cost('exam25Questions') * examBlocks);
    const examTotal = charged(examChapterTotal + examBlockTotal);
    const examples = [
        {
            title: text.costingExampleMinimumTitle,
            formula: text.costingExampleFixedText
                .replace('{name}', text.costingFinetune)
                .replace('{cost}', amount(charged(cost('finetune'))))
        },
        {
            title: text.costingExampleBookTitle,
            formula: text.costingExampleStructureText
                .replace('{structureCost}', amount(charged(cost('bookStructure'))))
                .replace('{deepStructureCost}', amount(charged(cost('deepStructure'))))
        },
        {
            title: text.costingExampleDeepBookTitle,
            formula: text.costingExampleSectionText
                .replace('{count}', sectionCount)
                .replace('{cost}', amount(cost('sectionText')))
                .replace('{total}', amount(sectionTextTotal))
        },
        {
            title: text.costingExampleChapterTextTitle,
            formula: text.costingExampleChapterText
                .replace('{count}', chapterCount)
                .replace('{base}', amount(cost('chapterTextBase')))
                .replace('{level}', verbosity)
                .replace('{levelCost}', amount(cost('chapterTextLevel')))
                .replace('{unit}', amount(chapterTextUnit))
                .replace('{total}', amount(chapterTextTotal))
        },
        {
            title: text.costingExampleChapterMediaTitle,
            formula: text.costingExampleBookTotalText
                .replace('{subtotal}', amount(bookSubtotal))
                .replace('{minimum}', amount(cost('minimum')))
                .replace('{total}', amount(bookTotal))
        },
        {
            title: text.costingExampleExamTitle,
            formula: text.costingExampleExamText
                .replace('{chapters}', examChapters)
                .replace('{chapterTotal}', amount(examChapterTotal))
                .replace('{questions}', examQuestions)
                .replace('{blocks}', examBlocks)
                .replace('{blockTotal}', amount(examBlockTotal))
                .replace('{total}', amount(examTotal))
        }
    ];

    const list = document.createElement('ol');
    examples.forEach((example) => {
        list.appendChild(createPortalCostingExample(example.title, example.formula));
    });
    section.appendChild(list);

    return section;
}

function renderPortalCosting(text) {
    const content = document.getElementById('portalCostingContent');
    if (!content) {
        return;
    }

    clearElement(content);

    if (!portalProfileFinance) {
        const message = document.createElement('div');
        message.className = 'portal-list-message';
        message.textContent = text.portalCostingUnavailable;
        content.appendChild(message);
        return;
    }

    const card = document.createElement('section');
    card.className = 'portal-costing-card';

    const body = document.createElement('div');
    body.className = 'portal-costing-body';

    const groups = document.createElement('div');
    groups.className = 'portal-finance-groups';

    const financeBase = document.createElement('div');
    financeBase.className = 'portal-finance-base';
    financeBase.appendChild(createPortalCostingField(text.creditsAvailable, portalProfileFinance.credits));
    groups.appendChild(financeBase);

    const costingOptions = document.createElement('div');
    costingOptions.className = 'portal-costing-options';

    if (portalProfileFinance.costing) {
        portalFinanceGroups.forEach((group) => {
            costingOptions.appendChild(renderPortalFinanceGroup(group, portalProfileFinance.costing, text));
        });
        costingOptions.appendChild(renderPortalCostingExamples(portalProfileFinance.costing, text));
    } else {
        const message = document.createElement('div');
        message.className = 'portal-list-message';
        message.textContent = text.portalCostingUnavailable;
        costingOptions.appendChild(message);
    }

    groups.appendChild(costingOptions);
    body.appendChild(groups);
    card.appendChild(body);
    content.appendChild(card);
}

function openPortalCostingDialog(text) {
    const dialog = document.getElementById('portalCostingDialog');
    if (!dialog) {
        return;
    }

    portalCostingLastFocus = document.activeElement;
    dialog.hidden = false;
    renderPortalCosting(text);
}

function closePortalCostingDialog() {
    const dialog = document.getElementById('portalCostingDialog');
    if (!dialog || dialog.hidden) {
        return;
    }

    dialog.hidden = true;

    if (portalCostingLastFocus && typeof portalCostingLastFocus.focus === 'function') {
        portalCostingLastFocus.focus();
    }

    portalCostingLastFocus = null;
}

function bindPortalCostingDialog() {
    const dialog = document.getElementById('portalCostingDialog');
    const okButton = document.getElementById('portalCostingOkButton');

    if (okButton && okButton.dataset.closeBound !== 'true') {
        okButton.dataset.closeBound = 'true';
        okButton.addEventListener('click', closePortalCostingDialog);
    }

    if (dialog && dialog.dataset.closeBound !== 'true') {
        dialog.dataset.closeBound = 'true';
        dialog.addEventListener('click', (event) => {
            if (event.target?.dataset?.costingClose === 'true') {
                closePortalCostingDialog();
            }
        });
    }

    document.addEventListener('keydown', (event) => {
        const currentDialog = document.getElementById('portalCostingDialog');
        if (event.key === 'Escape' && currentDialog && !currentDialog.hidden) {
            closePortalCostingDialog();
        }
    });
}

function formatPortalDateTime(value, language) {
    if (!value) {
        return '';
    }

    const date = new Date(value);
    if (Number.isNaN(date.getTime())) {
        return '';
    }

    const locale = language === 'fr' ? 'fr-CA' : 'en-CA';
    return date.toLocaleString(locale, {
        year: 'numeric',
        month: 'long',
        day: 'numeric',
        hour: '2-digit',
        minute: '2-digit'
    });
}

function getPortalEventSearchText(eventInfo, language, text) {
    return normalizePortalSearchText([
        eventInfo.message,
        formatPortalDateTime(eventInfo.date, language)
    ].filter(Boolean).join(' '));
}

function createPortalEventItem(eventInfo, language, text, language) {

    const item = document.createElement('article');
    item.className = 'portal-event-item';
    item.dataset.searchText = getPortalEventSearchText(eventInfo, language, text);

    const message = document.createElement('p');
    message.className = 'portal-event-message';

    var text = eventInfo.message || '';

    // Add the operation cost if included in the event
    if (eventInfo.cost) {       
        var costLabel = translationsp['cost'][language];
        text = `${text} (${costLabel}=${eventInfo.cost})`;
    }

    message.textContent = text;

    item.appendChild(message);

    const date = document.createElement('p');
    date.className = 'portal-event-date';
    date.textContent = formatPortalDateTime(eventInfo.date, language);
    item.appendChild(date);

    return item;
}

function applyPortalEventsFilter() {
    const list = document.getElementById('portalEventsList');
    const input = document.getElementById('portalEventsSearch');
    if (!list || !input) {
        return;
    }

    const query = normalizePortalSearchText(input.value);
    const items = Array.from(list.querySelectorAll('.portal-event-item'));
    let visibleCount = 0;

    items.forEach((item) => {
        const isVisible = !query || item.dataset.searchText.includes(query);
        item.hidden = !isVisible;
        if (isVisible) {
            visibleCount++;
        }
    });

    const status = query ? `${visibleCount}/${items.length}` : `${items.length}`;
    setPortalListStatus('portalEventsStatus', status, 'loaded');
}

function renderPortalEvents(text, language) {
    const list = document.getElementById('portalEventsList');
    if (!list) {
        return;
    }

    const events = [...portalProfileEvents].sort((left, right) => {
        return new Date(right.date || 0).getTime() - new Date(left.date || 0).getTime();
    });

    clearElement(list);
    setPortalListStatus('portalEventsStatus', `${events.length}`, 'loaded');

    if (events.length === 0) {
        const message = document.createElement('div');
        message.className = 'portal-list-message';
        message.textContent = text.portalEventsEmpty;
        list.appendChild(message);
        return;
    }

    var language = getStoredPortalLanguage();

    events.forEach((eventInfo) => {
        list.appendChild(createPortalEventItem(eventInfo, language, text, language));
    });

    applyPortalEventsFilter();
}

function openPortalEventDialog(text) {
    const dialog = document.getElementById('portalEventDialog');
    const search = document.getElementById('portalEventsSearch');
    if (!dialog) {
        return;
    }

    const { language } = getPortalText();
    portalEventsLastFocus = document.activeElement;
    dialog.hidden = false;
    clearPortalInput('portalEventsSearch');
    renderPortalEvents(text, language);

    if (search) {
        search.focus();
    }
}

function closePortalEventDialog() {
    const dialog = document.getElementById('portalEventDialog');
    if (!dialog || dialog.hidden) {
        return;
    }

    dialog.hidden = true;

    if (portalEventsLastFocus && typeof portalEventsLastFocus.focus === 'function') {
        portalEventsLastFocus.focus();
    }

    portalEventsLastFocus = null;
}

function bindPortalEventDialog() {
    const dialog = document.getElementById('portalEventDialog');
    const search = document.getElementById('portalEventsSearch');
    const okButton = document.getElementById('portalEventsOkButton');

    if (search && search.dataset.filterBound !== 'true') {
        search.dataset.filterBound = 'true';
        search.addEventListener('input', applyPortalEventsFilter);
    }

    if (okButton && okButton.dataset.closeBound !== 'true') {
        okButton.dataset.closeBound = 'true';
        okButton.addEventListener('click', closePortalEventDialog);
    }

    if (dialog && dialog.dataset.closeBound !== 'true') {
        dialog.dataset.closeBound = 'true';
        dialog.addEventListener('click', (event) => {
            if (event.target?.dataset?.eventClose === 'true') {
                closePortalEventDialog();
            }
        });
    }

    document.addEventListener('keydown', (event) => {
        const currentDialog = document.getElementById('portalEventDialog');
        if (event.key === 'Escape' && currentDialog && !currentDialog.hidden) {
            closePortalEventDialog();
        }
    });
}

function openPortalCatalogDialog(text) {
    const dialog = document.getElementById('portalCatalogDialog');
    const search = document.getElementById('portalCatalogSearch');
    if (!dialog) {
        return;
    }

    portalCatalogLastFocus = document.activeElement;
    dialog.hidden = false;
    clearPortalInput('portalCatalogSearch');
    document.querySelectorAll('[data-portal-catalog-language]').forEach(input => { input.checked = false; });
    clearPortalInput('portalCatalogTags');
    const sort = document.getElementById('portalCatalogSort');
    if (sort) sort.value = 'relevance';
    resetPortalCheckbox('portalCatalogFilterBooks');
    resetPortalCheckbox('portalCatalogFilterExams');
    setPortalCatalogStatus('', '');
    renderPortalCatalogMessage(text.portalCatalogPrompt);

    if (search) {
        search.focus();
    }
}

function closePortalCatalogDialog() {
    const dialog = document.getElementById('portalCatalogDialog');
    if (!dialog || dialog.hidden) {
        return;
    }

    if (portalCatalogSearchTimer) {
        window.clearTimeout(portalCatalogSearchTimer);
        portalCatalogSearchTimer = null;
    }

    closePortalCatalogSummaryDialog();
    dialog.hidden = true;

    if (portalCatalogLastFocus && typeof portalCatalogLastFocus.focus === 'function') {
        portalCatalogLastFocus.focus();
    }

    portalCatalogLastFocus = null;
}

function getPortalCatalogKindFilters() {
    const bookFilter = document.getElementById('portalCatalogFilterBooks');
    const examFilter = document.getElementById('portalCatalogFilterExams');

    return {
        book: bookFilter?.checked !== false,
        exam: examFilter?.checked !== false
    };
}

function ensurePortalCatalogKindFilterSelection(changedInput) {
    const bookFilter = document.getElementById('portalCatalogFilterBooks');
    const examFilter = document.getElementById('portalCatalogFilterExams');

    if (!bookFilter || !examFilter || bookFilter.checked || examFilter.checked) {
        return;
    }

    const fallback = changedInput === bookFilter ? examFilter : bookFilter;
    fallback.checked = true;
}

function applyPortalCatalogKindFilter() {
    const results = document.getElementById('portalCatalogResults');
    if (!results) {
        return;
    }

    const filters = getPortalCatalogKindFilters();
    const items = Array.from(results.querySelectorAll('.portal-catalog-result'));
    const filteredEmpty = results.querySelector('[data-catalog-filter-empty="true"]');
    if (items.length === 0) {
        if (filteredEmpty) {
            filteredEmpty.hidden = true;
        }
        return;
    }

    let visibleCount = 0;

    items.forEach((item) => {
        const kind = item.dataset.kind || 'book';
        const isVisible = kind === 'exam' ? filters.exam : filters.book;
        item.hidden = !isVisible;
        if (isVisible) {
            visibleCount++;
        }
    });

    const isFiltered = !filters.book || !filters.exam;
    const { text } = getPortalText();
    const count = isFiltered ? `${visibleCount}/${items.length}` : items.length;
    setPortalCatalogStatus(text.portalCatalogResultCount.replace('{count}', count), 'loaded');

    if (filteredEmpty) {
        filteredEmpty.hidden = visibleCount > 0;
    } else if (visibleCount === 0) {
        const empty = document.createElement('div');
        empty.className = 'portal-catalog-message';
        empty.dataset.catalogFilterEmpty = 'true';
        empty.textContent = text.portalCatalogEmpty;
        results.appendChild(empty);
    }
}

function schedulePortalCatalogSearch() {
    const { language, text } = getPortalText();
    const search = document.getElementById('portalCatalogSearch');
    const keywords = search?.value?.trim() || '';

    if (portalCatalogSearchTimer) {
        window.clearTimeout(portalCatalogSearchTimer);
        portalCatalogSearchTimer = null;
    }

    portalCatalogSearchRequestId++;

    if (!keywords) {
        setPortalCatalogStatus('', '');
        renderPortalCatalogMessage(text.portalCatalogPrompt);
        return;
    }

    setPortalCatalogStatus(text.portalCatalogSearching, 'loading');
    renderPortalCatalogMessage(text.portalCatalogSearching);

    const requestId = portalCatalogSearchRequestId;
    portalCatalogSearchTimer = window.setTimeout(async () => {
        const accessToken = getPortalAccessToken();
        if (!accessToken) {
            setPortalCatalogStatus(text.portalFailedStatus, 'error');
            renderPortalCatalogMessage(text.portalSignInForContent, 'error');
            return;
        }

        try {
            const response = await searchPortalCatalog(getPortalCatalogSearchRequest(keywords), accessToken);
            if (requestId !== portalCatalogSearchRequestId) {
                return;
            }

            renderPortalCatalogResults(response, text, language);
        } catch (error) {
            if (requestId !== portalCatalogSearchRequestId) {
                return;
            }

            console.warn(error);
            setPortalCatalogStatus(text.portalFailedStatus, 'error');
            renderPortalCatalogMessage(`${text.portalCatalogFailed} ${error.message || ''}`.trim(), 'error');
        }
    }, 1000);
}

function getPortalCatalogSearchRequest(query) {
    const split = (value) => String(value || '').split(',').map(value => value.trim()).filter(Boolean);
    const books = document.getElementById('portalCatalogFilterBooks');
    const exams = document.getElementById('portalCatalogFilterExams');
    return {
        query,
        kinds: [books?.checked ? 'book' : null, exams?.checked ? 'exam' : null].filter(Boolean),
        languages: Array.from(document.querySelectorAll('[data-portal-catalog-language]:checked')).map(input => input.value),
        tags: split(document.getElementById('portalCatalogTags')?.value),
        sort: document.getElementById('portalCatalogSort')?.value || 'relevance',
        pageSize: 10
    };
}

function bindPortalCatalogDialog() {
    const dialog = document.getElementById('portalCatalogDialog');
    const summaryDialog = document.getElementById('portalCatalogSummaryDialog');
    const button = document.getElementById('portalCatalogButton');
    const search = document.getElementById('portalCatalogSearch');
    const closeButton = document.getElementById('portalCatalogCloseButton');
    const summaryCloseButton = document.getElementById('portalCatalogSummaryCloseButton');

    if (button && button.dataset.catalogBound !== 'true') {
        button.dataset.catalogBound = 'true';
        button.addEventListener('click', () => openPortalCatalogDialog(getPortalText().text));
    }

    if (search && search.dataset.catalogBound !== 'true') {
        search.dataset.catalogBound = 'true';
        search.addEventListener('input', schedulePortalCatalogSearch);
    }

    ['portalCatalogTags', 'portalCatalogSort'].forEach((id) => {
        const input = document.getElementById(id);
        if (!input || input.dataset.catalogBound === 'true') return;
        input.dataset.catalogBound = 'true';
        input.addEventListener('input', schedulePortalCatalogSearch);
        input.addEventListener('change', schedulePortalCatalogSearch);
    });

    document.querySelectorAll('[data-portal-catalog-language]').forEach((input) => {
        if (input.dataset.catalogBound === 'true') return;
        input.dataset.catalogBound = 'true';
        input.addEventListener('change', schedulePortalCatalogSearch);
    });

    ['portalCatalogFilterBooks', 'portalCatalogFilterExams'].forEach((id) => {
        const input = document.getElementById(id);
        if (!input || input.dataset.catalogFilterBound === 'true') {
            return;
        }

        input.dataset.catalogFilterBound = 'true';
        input.addEventListener('change', () => {
            ensurePortalCatalogKindFilterSelection(input);
            applyPortalCatalogKindFilter();
        });
    });

    if (closeButton && closeButton.dataset.closeBound !== 'true') {
        closeButton.dataset.closeBound = 'true';
        closeButton.addEventListener('click', closePortalCatalogDialog);
    }

    if (summaryCloseButton && summaryCloseButton.dataset.closeBound !== 'true') {
        summaryCloseButton.dataset.closeBound = 'true';
        summaryCloseButton.addEventListener('click', closePortalCatalogSummaryDialog);
    }

    if (dialog && dialog.dataset.closeBound !== 'true') {
        dialog.dataset.closeBound = 'true';
        dialog.addEventListener('click', (event) => {
            if (event.target?.dataset?.catalogClose === 'true') {
                closePortalCatalogDialog();
            }
        });
    }

    if (summaryDialog && summaryDialog.dataset.closeBound !== 'true') {
        summaryDialog.dataset.closeBound = 'true';
        summaryDialog.addEventListener('click', (event) => {
            if (event.target?.dataset?.catalogSummaryClose === 'true') {
                closePortalCatalogSummaryDialog();
            }
        });
    }

    document.addEventListener('keydown', (event) => {
        const currentSummaryDialog = document.getElementById('portalCatalogSummaryDialog');
        if (event.key === 'Escape' && currentSummaryDialog && !currentSummaryDialog.hidden) {
            closePortalCatalogSummaryDialog();
            return;
        }

        const currentDialog = document.getElementById('portalCatalogDialog');
        if (event.key === 'Escape' && currentDialog && !currentDialog.hidden) {
            closePortalCatalogDialog();
        }
    });
}

function sortPortalCollectionItems(items) {
    return [...items].sort((left, right) => {
        return new Date(right.created || right.date || 0).getTime() - new Date(left.created || left.date || 0).getTime();
    });
}

function isPortalCatalogLinkedContent(content) {
    return content?.isCatalogLinked === true || content?.IsCatalogLinked === true;
}

function createPortalBookListItem(book, text, language) {
    const bookId = book.bid || '';
    const bid = encodeURIComponent(bookId);
    const created = formatPortalDate(book.created || book.date, language);
    const detail = book.subject || '';
    const title = book.title || text.portalUntitledBook;
    const isCatalogLinked = isPortalCatalogLinkedContent(book);
    const status = isCatalogLinked ? null : {
        label: book.isPublished === true ? text.portalPublishedStatus : text.portalUnpublishedStatus,
        state: book.isPublished === true ? 'published' : 'unpublished'
    };
    const actions = [];

    if (bid) {
        actions.push({
            label: text.portalReadAction,
            icon: 'read',
            kind: 'read',
            href: `bookreader.html?bid=${bid}&authv=portal-callback-20260620`
        });
        actions.push({
            label: text.portalEditAction,
            symbol: '✎',
            kind: 'edit',
            href: `bookeditor.html?bid=${bid}&authv=portal-callback-20260620`
        });
        if (!isCatalogLinked) {
            actions.push(createPortalPublishAction(bookId, book.isPublished === true, {
                publishLabel: text.portalPublishAction,
                unpublishLabel: text.portalUnpublishAction,
                publishConfirmTitle: text.portalPublishConfirmTitle,
                unpublishConfirmTitle: text.portalUnpublishConfirmTitle,
                publishConfirmButtonText: text.portalPublishConfirmConfirm,
                unpublishConfirmButtonText: text.portalUnpublishConfirmConfirm,
                unpublishConfirmationWord: text.portalUnpublishConfirmWord,
                publishedStatusLabel: text.portalPublishedStatus,
                unpublishedStatusLabel: text.portalUnpublishedStatus,
                publishConfirmMessage: text.portalPublishBookConfirm.replace('{title}', book.title || text.portalUntitledBook),
                unpublishConfirmMessage: text.portalUnpublishBookConfirm.replace('{title}', book.title || text.portalUntitledBook),
                publishFailedMessage: text.portalPublishBookFailed,
                unpublishFailedMessage: text.portalUnpublishBookFailed
            }));
        }
        actions.push({
            label: text.portalDeleteBookAction,
            symbol: '×',
            kind: 'delete',
            onClick: (event) => handlePortalDeleteAction(event, {
                url: `/collection/book/${bid}`,
                confirmMessage: (isCatalogLinked ? text.portalDeleteCatalogLinkedBookConfirm : text.portalDeleteBookConfirm)
                    .replace('{title}', book.title || text.portalUntitledBook),
                blockDeleteWhenPublished: true,
                blockedContentKind: 'book',
                blockedContentTitle: book.title || text.portalUntitledBook,
                confirmationWord: text.portalDeleteConfirmWord,
                failedMessage: text.portalDeleteBookFailed,
                listId: 'portalBooksList',
                statusId: 'portalBooksStatus',
                inputId: 'portalBooksSearch'
            })
        });
    }

    return createPortalListItem({
        portalKind: 'book',
        contentId: bookId,
        isPublished: book.isPublished === true,
        isCatalogLinked,
        titleIcon: 'book',
        titleIconLabel: text.portalBookType,
        title,
        status,
        meta: created,
        detail,
        searchText: `${title} ${created} ${detail}`,
        actions
    });
}

function createPortalExamListItem(exam, text, language) {
    const examId = exam.bid || exam.eid || '';
    const eid = encodeURIComponent(examId);
    const created = formatPortalDate(exam.created || exam.date, language);
    const detail = '';
    const title = exam.title || text.portalUntitledExam;
    const isCatalogLinked = isPortalCatalogLinkedContent(exam);
    const status = isCatalogLinked ? null : {
        label: exam.isPublished === true ? text.portalPublishedStatus : text.portalUnpublishedStatus,
        state: exam.isPublished === true ? 'published' : 'unpublished'
    };
    const actions = [];

    if (eid) {
        actions.push({
            label: text.portalEditAction,
            symbol: '✎',
            kind: 'edit',
            href: `exameditor.html?eid=${eid}&authv=portal-callback-20260620`
        });
        if (!isCatalogLinked) {
            actions.push(createPortalPublishAction(examId, exam.isPublished === true, {
                publishLabel: text.portalPublishAction,
                unpublishLabel: text.portalUnpublishAction,
                publishConfirmTitle: text.portalPublishConfirmTitle,
                unpublishConfirmTitle: text.portalUnpublishConfirmTitle,
                publishConfirmButtonText: text.portalPublishConfirmConfirm,
                unpublishConfirmButtonText: text.portalUnpublishConfirmConfirm,
                unpublishConfirmationWord: text.portalUnpublishConfirmWord,
                publishedStatusLabel: text.portalPublishedStatus,
                unpublishedStatusLabel: text.portalUnpublishedStatus,
                publishConfirmMessage: text.portalPublishExamConfirm.replace('{title}', exam.title || text.portalUntitledExam),
                unpublishConfirmMessage: text.portalUnpublishExamConfirm.replace('{title}', exam.title || text.portalUntitledExam),
                publishFailedMessage: text.portalPublishExamFailed,
                unpublishFailedMessage: text.portalUnpublishExamFailed
            }));
        }
        actions.push({
            label: text.portalDeleteExamAction,
            symbol: '×',
            kind: 'delete',
            onClick: (event) => handlePortalDeleteAction(event, {
                url: `/collection/exam/${eid}`,
                confirmMessage: (isCatalogLinked ? text.portalDeleteCatalogLinkedExamConfirm : text.portalDeleteExamConfirm)
                    .replace('{title}', exam.title || text.portalUntitledExam),
                blockDeleteWhenPublished: true,
                blockedContentKind: 'exam',
                blockedContentTitle: exam.title || text.portalUntitledExam,
                confirmationWord: text.portalDeleteConfirmWord,
                failedMessage: text.portalDeleteExamFailed,
                listId: 'portalBooksList',
                statusId: 'portalBooksStatus',
                inputId: 'portalBooksSearch'
            })
        });
    }

    return createPortalListItem({
        portalKind: 'exam',
        contentId: examId,
        isPublished: exam.isPublished === true,
        isCatalogLinked,
        titleIcon: 'exam',
        titleIconLabel: text.portalExamType,
        title,
        status,
        meta: created,
        detail,
        searchText: `${title} ${created} ${detail}`,
        actions
    });
}

function renderPortalBooks(collection, text, language, examsCollection = null) {
    const list = document.getElementById('portalBooksList');
    if (!list) {
        return;
    }

    const books = getPortalItems(collection).map((item) => ({ ...item, portalKind: 'book' }));
    const exams = getPortalItems(examsCollection).map((item) => ({ ...item, portalKind: 'exam' }));
    const items = sortPortalCollectionItems([...books, ...exams]);
    updatePortalCollectionContentKeys(items);
    updatePortalCatalogCollectionActions();
    clearElement(list);
    setPortalListStatus('portalBooksStatus', `${items.length}`, 'loaded');

    if (items.length === 0) {
        renderPortalListMessage('portalBooksList', text.portalBooksEmpty);
        return;
    }

    items.forEach((item) => {
        list.appendChild(item.portalKind === 'exam'
            ? createPortalExamListItem(item, text, language)
            : createPortalBookListItem(item, text, language));
    });

    applyPortalListFilter('portalBooksList', 'portalBooksSearch', 'portalBooksStatus');
}

function getPortalProjectDetail(project, text) {
    const exams = Array.isArray(project.exams) ? project.exams : [];
    const examCountText = text.portalExamCount.replace('{count}', exams.length);
    const successRate = Number(project.successRate);
    const rate = Number.isFinite(successRate) ? `${successRate}%` : text.portalNoRate;
    const activeSession = (Array.isArray(project.sessions) ? project.sessions : [])
        .some((session) => session.isActive === true);
    const sessionText = activeSession ? text.portalActiveSession : text.portalNoActiveSession;

    return `${examCountText} | ${text.portalSuccessRate.replace('{rate}', rate)} | ${sessionText}`;
}

function getPortalProjectStudyHref(project) {
    const exams = Array.isArray(project.exams) ? project.exams : [];
    const bid = exams.map(exam => exam.bid || exam.eid).find(Boolean);

    if (!bid) {
        return 'examrevision.html?authv=portal-callback-20260620';
    }

    return `examrevision.html?bid=${encodeURIComponent(bid)}&authv=portal-callback-20260620`;
}

function renderPortalProjects(collection, text, language) {
    const list = document.getElementById('portalProjectsList');
    if (!list) {
        return;
    }

    const items = getPortalItems(collection);
    clearElement(list);
    setPortalListStatus('portalProjectsStatus', `${items.length}`, 'loaded');

    if (items.length === 0) {
        renderPortalListMessage('portalProjectsList', text.portalProjectsEmpty);
        return;
    }

    items.forEach((project) => {
        const projectId = encodeURIComponent(project.id || '');
        const created = formatPortalDate(project.date, language);
        const reviewChapters = Array.isArray(project.reviewChapterTitles)
            ? project.reviewChapterTitles.filter(Boolean).join(', ')
            : '';
        const detail = reviewChapters || getPortalProjectDetail(project, text);
        const actions = [
            {
                label: text.portalStudyAction,
                icon: 'read',
                kind: 'study',
                href: getPortalProjectStudyHref(project)
            }
        ];

        if (projectId) {
            actions.push({
                label: text.portalDeleteProjectAction,
                symbol: '×',
                kind: 'delete',
                onClick: (event) => handlePortalDeleteAction(event, {
                    url: `/revisionproject/${projectId}`,
                    confirmMessage: text.portalDeleteProjectConfirm.replace('{title}', project.name || text.portalUntitledProject),
                    confirmationWord: text.portalDeleteConfirmWord,
                    failedMessage: text.portalDeleteProjectFailed,
                    listId: 'portalProjectsList',
                    statusId: 'portalProjectsStatus',
                    inputId: 'portalProjectsSearch'
                })
            });
        }

        list.appendChild(createPortalListItem({
            portalKind: 'project',
            title: project.name || text.portalUntitledProject,
            meta: created,
            detail,
            searchText: `${project.name || ''} ${created} ${detail}`,
            actions
        }));
    });

    applyPortalListFilter('portalProjectsList', 'portalProjectsSearch', 'portalProjectsStatus');
}

async function renderPortalCollections(accessToken, text, language) {
    if (!accessToken) {
        clearPortalCollections();
        return;
    }

    const requestId = ++portalCollectionsRequestId;
    setPortalLibraryVisible(true);
    setPortalListStatus('portalBooksStatus', text.portalLoading, 'loading');
    setPortalListStatus('portalProjectsStatus', text.portalLoading, 'loading');
    renderPortalListMessage('portalBooksList', text.portalLoadingBooks);
    renderPortalListMessage('portalProjectsList', text.portalLoadingProjects);

    const [booksResult, examsResult, projectsResult] = await Promise.allSettled([
        fetchPortalCollection('/collection/books', accessToken),
        fetchPortalCollection('/collection/exams', accessToken),
        fetchPortalCollection('/revisionproject/projects', accessToken)
    ]);

    if (requestId !== portalCollectionsRequestId) {
        return;
    }

    if (booksResult.status === 'fulfilled' || examsResult.status === 'fulfilled') {
        if (booksResult.status !== 'fulfilled') {
            console.warn(booksResult.reason);
        }

        if (examsResult.status !== 'fulfilled') {
            console.warn(examsResult.reason);
        }

        renderPortalBooks(
            booksResult.status === 'fulfilled' ? booksResult.value : null,
            text,
            language,
            examsResult.status === 'fulfilled' ? examsResult.value : null);
    } else {
        console.warn(booksResult.reason);
        console.warn(examsResult.reason);
        setPortalListStatus('portalBooksStatus', text.portalFailedStatus, 'error');
        renderPortalListMessage('portalBooksList', text.portalBooksFailed);
    }

    if (projectsResult.status === 'fulfilled') {
        renderPortalProjects(projectsResult.value, text, language);
    } else {
        console.warn(projectsResult.reason);
        setPortalListStatus('portalProjectsStatus', text.portalFailedStatus, 'error');
        renderPortalListMessage('portalProjectsList', text.portalProjectsFailed);
    }
}

document.addEventListener('DOMContentLoaded', async () => {
    void loadPortalServiceVersion();
    // Resolve authentication before selecting the language so a connected
    // profile can override the language supplied by the promotional site.
    const session = await loadPortalSession();
    const { language, text } = getPortalText();
    const grid = document.getElementById('moduleGrid');

    if (!grid || !text) {
        return;
    }

    applyStaticTranslations(language, text);
    const aboutLink = document.getElementById('aboutLink');
    if (aboutLink) {
        aboutLink.href = session
            ? 'about.html'
            : `about.html?lang=${encodeURIComponent(language)}`;
    }
    populateModuleFilter(text);
    renderModuleGrid(text);
    bindPortalListFilter('portalBooksList', 'portalBooksSearch', 'portalBooksStatus');
    bindPortalCollectionKindFilters();
    bindPortalListFilter('portalProjectsList', 'portalProjectsSearch', 'portalProjectsStatus');
    bindPortalLoginRequiredDialog();
    bindPortalCostingDialog();
    bindPortalEventDialog();
    bindPortalCatalogDialog();
    bindPortalActionMenus();

    const filter = document.getElementById('moduleFilter');
    if (filter) {
        filter.addEventListener('change', () => renderModuleGrid(text, filter.value));
    }

    if (!session) {
        positionPortalLearningNote(false);
        portalProfileRequestId++;
        renderPortalAccount(null, null, text);
        renderPortalCollections(null, text, language);
        return;
    }

    positionPortalLearningNote(true);
    const profileRequestId = ++portalProfileRequestId;
    const account = getPortalAccount(session);
    renderPortalAccount(account, null, text);
    loadPortalProfile().then((profile) => {
        if (profileRequestId === portalProfileRequestId && getPortalAccessToken() === session) {
            renderPortalAccount(account, profile, text);
        }
    });
    renderPortalCollections(session, text, language);
});
