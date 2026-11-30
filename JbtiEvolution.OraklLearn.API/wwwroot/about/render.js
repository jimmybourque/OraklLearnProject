// ----------------------------------------------------------
// Load data after all files are loaded
// ----------------------------------------------------------
window.addEventListener("load", function () {

    (async () => {
        await setAboutLanguage();
        buildTopMenu('about');

        document.documentElement.lang = lang;
        document.querySelectorAll('[data-language-content]').forEach((content) => {
            content.hidden = content.dataset.languageContent !== lang;
        });
    })();
});

async function setAboutLanguage() {
    const queryLanguage = new URLSearchParams(window.location.search).get('lang')?.toLowerCase();

    try {
        const response = await fetch('/auth/me', {
            method: 'GET',
            redirect: 'manual'
        });

        if (!response.ok && (queryLanguage === 'fr' || queryLanguage === 'en')) {
            lang = queryLanguage;
            return;
        }
    } catch {
        if (queryLanguage === 'fr' || queryLanguage === 'en') {
            lang = queryLanguage;
            return;
        }
    }

    switchLanguage();
}
