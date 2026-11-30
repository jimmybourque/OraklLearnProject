(function () {
    function bindEvents() {
        document.querySelectorAll('[data-csp-action="saveSettings"]').forEach((element) => {
            element.addEventListener('click', () => saveSettings());
        });
    }

    if (document.readyState === 'loading')
        document.addEventListener('DOMContentLoaded', bindEvents, { once: true });
    else
        bindEvents();
})();
