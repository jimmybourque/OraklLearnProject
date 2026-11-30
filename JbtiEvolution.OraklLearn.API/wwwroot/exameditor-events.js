(function () {
    const actions = {
        hideMenusExam: (event) => hideMenusExam(event),
        hideMenusEditor: () => hideMenusEditor(),
        loadExamModal: () => loadExamModal(),
        saveExam: () => saveExam(),
        showExamInfoModal: () => showExamInfoModal(),
        toggleMenuFilters: (event) => toggleMenuFilters(event),
        menuFilterFlagged: () => menuFilterReviewEditor('flagged'),
        menuFilterMuted: () => menuFilterReviewEditor('muted'),
        menuFilterCurrent: () => menuFilterReviewEditor(lastReviewFilterMode == 'reviewed' ? 'reviewed' : 'toreview'),
        menuFilterCorrect: () => menuFilterReviewEditor('correct'),
        menuFilterIncorrect: () => menuFilterReviewEditor('incorrect'),
        menuFilterRemark: () => menuFilterReviewEditor('remark'),
        reviewExamModal: () => reviewExamModal(),
        menuToggleView: () => menuToggleView(),
        toggleTopMainMenu: (event) => toggleTopMainMenu(event),
        decreaseFontSize: () => decreaseFontSize(),
        increaseFontSize: () => increaseFontSize(),
        hideLoadExamModal: () => hideLoadExamModal(),
        hideExamInfoModal: () => hideExamInfoModal(),
        confirmExamInfoModal: () => confirmExamInfoModal(),
        hideReviewExamModal: () => hideReviewExamModal(),
        confirmReviewExamModal: () => confirmReviewExamModal(),
        closeGenericModal: () => closeGenericModal(),
        toggleRightMainMenu: (event) => toggleRightMainMenu(event),
        cacheIfSessionActive: () => {
            if (g_elements.sessionAlert.style.backgroundColor != 'darkgreen')
                setCache();
        }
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
