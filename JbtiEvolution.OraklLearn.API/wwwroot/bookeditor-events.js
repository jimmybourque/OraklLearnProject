// External event wiring for bookeditor.html.
(function () {
    const actions = {
        clearMenus: (event) => clearMenus(event),
        stopPropagation: (event) => event.stopPropagation(),
        toggleLeftMainMenu: (event) => toggleLeftMainMenu(event),
        loadBookModal: () => loadBookModal(),
        saveCurrentBook: () => saveCurrentBook(),
        showBookInfoModal: () => showBookInfoModal(),
        showSpellingCheckModal: () => showSpellingCheckModal(),
        showTextExpansionModal: () => showTextExpansionModal(),
        showRefactorTextModal: () => showRefactorTextModal(),
        showContentTunerModal: () => showContentTunerModal(),
        showWriterModal: () => showWriterModal(),
        showContentKpiModal: () => showContentKpiModal(),
        showGenMediaModal: () => showGenMediaModal(),
        togglePreview: () => togglePreview(),
        hideMenusEditor: () => hideMenusEditor(),
        zoomImage: (event) => zoomImage(event),
        importImage: () => importImage(),
        removeImage: () => removeImage(),
        closeContentKpiToolbox: () => closeContentKpiToolbox(),
        filterKpiMeasures: () => filterKpiMeasures(),
        editor_toggleBold: () => editor.toggleBold(),
        editor_toggleItalic: () => editor.toggleItalic(),
        editor_toggleStrikethrough: () => editor.toggleStrikethrough(),
        incrementHeading: () => incrementHeading(),
        editor_toggleOrderedList: () => editor.toggleOrderedList(),
        editor_toggleUnorderedList: () => editor.toggleUnorderedList(),
        editor_toggleCodeBlock: () => editor.toggleCodeBlock(),
        editor_drawHorizontalRule: () => editor.drawHorizontalRule(),
        insertMarkdownTable: () => insertMarkdownTable(),
        insertAcronym: () => insertAcronym(),
        editor_toggleLink: () => editor.toggleLink(),
        hideBookInfoModal: () => hideBookInfoModal(),
        confirmBookInfoModal: () => confirmBookInfoModal(),
        hideLoadBookModal: () => hideLoadBookModal(),
        hideSpellingCheckModal: () => hideSpellingCheckModal(),
        confirmSpellingCheckModal: () => confirmSpellingCheckModal(),
        closeGenericModal: () => closeGenericModal(),
        hideGenMediaModal: () => hideGenMediaModal(),
        gotoGenBookModal: () => gotoGenBookModal(),
        hideTextExpansionModal: () => hideTextExpansionModal(),
        confirmTextExpansionModal: () => confirmTextExpansionModal(),
        resetTunerOptions: () => resetTunerOptions(),
        hideContentTunerModal: () => hideContentTunerModal(),
        confirmContentTunerModal: () => confirmContentTunerModal(),
        resetContentKpiOptions: () => resetContentKpiOptions(),
        hideContentKpiModal: () => hideContentKpiModal(),
        confirmContentKpiModal: () => confirmContentKpiModal(),
        hideRefactorTextModal: () => hideRefactorTextModal(),
        confirmRefactorTextModal: () => confirmRefactorTextModal(),
        ignoreRunningTaskModal: () => ignoreRunningTaskModal(),
        hideRunningTaskModal: () => hideRunningTaskModal(),
        resetWriterOptions: () => resetWriterOptions(),
        hideWriterModal: () => hideWriterModal(),
        confirmWriterModal: () => confirmWriterModal(),
        cacheIfSessionActive: () => {
            if (g_elements.sessionAlert.style.backgroundColor != 'darkgreen')
                setCache();
        }
    };

    function runAction(element, event) {
        if (element.dataset.cspAction === 'removeKpiMeasure') {
            removeKpiMeasure(Number(element.dataset.kpiId));
            return;
        }

        const action = actions[element.dataset.cspAction?.replaceAll('.', '_')];
        if (action)
            action(event, element);
    }

    function bindEvents() {
        const body = document.body;
        const leftMenu = document.getElementById('left-main-menu');

        body.addEventListener('click', clearMenus);
        body.addEventListener('touchstart', clearMenus);

        leftMenu?.addEventListener('click', (event) => {
            const element = event.target.closest('[data-csp-action]');
            if (element && element !== leftMenu)
                runAction(element, event);

            event.stopPropagation();
        });

        document.querySelectorAll('[data-csp-input-action]').forEach((element) => {
            element.addEventListener('input', (event) => {
                if (event.currentTarget.dataset.cspInputAction === 'partTitleTextChange')
                    partTitleTextChange(event.currentTarget);
            });
        });

        document.addEventListener('click', (event) => {
            const element = event.target.closest('[data-csp-action]');
            if (element && element !== body && element !== leftMenu)
                runAction(element, event);
        });
    }

    if (document.readyState === 'loading')
        document.addEventListener('DOMContentLoaded', bindEvents, { once: true });
    else
        bindEvents();
})();
