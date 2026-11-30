(function () {
    const actions = {
        closeWindow: () => window.close(),
        toggleLeftMainMenu: (event) => toggleLeftMainMenu(event),
        toggleRightMainMenu: (event) => toggleRightMainMenu(event)
    };

    function bindEvents() {
        document.querySelectorAll('[data-csp-action]').forEach((element) => {
            element.addEventListener('click', (event) => {
                const action = actions[element.dataset.cspAction];
                if (action)
                    action(event);
            });
        });
    }

    if (document.readyState === 'loading')
        document.addEventListener('DOMContentLoaded', bindEvents, { once: true });
    else
        bindEvents();
})();
