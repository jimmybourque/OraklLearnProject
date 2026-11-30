(function () {
    const actions = {
        hideMenusExam: (event) => hideMenusExam(event),
        toggleLeftMainMenu: (event) => toggleLeftMainMenu(event),
        toggleRightMainMenu: (event) => toggleRightMainMenu(event),
        stopPropagation: (event) => event.stopPropagation()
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
