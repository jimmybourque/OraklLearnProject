(function () {
    let overlay;
    let status;
    let content;
    let listResponse;
    let confirmationOverlay;
    let confirmationTitle;
    let confirmationMessage;
    let confirmationDiscardRow;
    let confirmationRestoreRow;
    let confirmationDiscardCheckbox;
    let confirmationRestoreCheckbox;
    let comparisonPreferenceRow;
    let comparisonPreferenceCheckbox;
    let confirmationButton;
    let confirmationResolver;
    let confirmationKind;
    let isBound = false;
    let loadingOverlay;
    const comparisonPreferenceKey = 'content-history-hide-comparison-confirmation';

    function text() {
        return translations.contentHistory[lang];
    }

    function context() {
        const kind = document.body.dataset.contentHistoryKind;

        if (kind === 'book' && typeof book !== 'undefined' && book)
            return {
                kind: kind,
                id: book.bid,
                version: book.version,
                reload: function (expectedVersion) { return loadBook(book.bid, expectedVersion); }
            };

        if (kind === 'exam' && typeof data !== 'undefined' && data)
            return {
                kind: kind,
                id: data.eid,
                version: data.version,
                reload: function (expectedVersion) { return loadExam(data.eid, expectedVersion); }
            };

        return null;
    }

    function isDirty() {
        if (typeof g_elements !== 'undefined' && g_elements.edited === true)
            return true;

        return typeof edited !== 'undefined' && edited === true;
    }

    function endpoint(ctx) {
        return ctx.kind === 'book'
            ? '/bookeditor/book/' + ctx.id
            : '/exameditor/exam/' + ctx.id;
    }

    function createDialog() {
        overlay = document.createElement('div');
        overlay.className = 'content-history-overlay';
        overlay.hidden = true;

        const dialog = document.createElement('section');
        dialog.className = 'content-history-dialog';
        dialog.setAttribute('role', 'dialog');
        dialog.setAttribute('aria-modal', 'true');

        const header = document.createElement('header');
        header.className = 'content-history-header';

        const title = document.createElement('h2');
        title.textContent = text().title;

        const close = document.createElement('button');
        close.type = 'button';
        close.className = 'content-history-close';
        close.setAttribute('aria-label', text().close);
        close.textContent = '×';
        close.addEventListener('click', hide);

        header.append(title, close);

        const body = document.createElement('div');
        body.className = 'content-history-body';

        status = document.createElement('div');
        status.className = 'content-history-status';
        status.setAttribute('aria-live', 'polite');

        content = document.createElement('div');
        body.append(status, content);
        dialog.append(header, body);
        overlay.append(dialog);
        overlay.addEventListener('click', function (event) {
            if (event.target === overlay)
                hide();
        });
        document.body.append(overlay);

        createConfirmationDialog();
        createLoadingOverlay();
    }

    function createConfirmationDialog() {
        confirmationOverlay = document.createElement('div');
        confirmationOverlay.className = 'content-history-confirmation-overlay';
        confirmationOverlay.hidden = true;

        const dialog = document.createElement('section');
        dialog.className = 'content-history-confirmation-dialog';
        dialog.setAttribute('role', 'dialog');
        dialog.setAttribute('aria-modal', 'true');

        confirmationTitle = document.createElement('div');
        confirmationTitle.className = 'content-history-confirmation-title';
        confirmationTitle.textContent = text().confirmTitle;

        const body = document.createElement('div');
        body.className = 'content-history-confirmation-body';

        confirmationMessage = document.createElement('p');
        confirmationMessage.className = 'content-history-confirmation-message';
        confirmationMessage.hidden = true;

        confirmationDiscardRow = confirmationOption('content-history-confirm-discard', text().confirmDiscard);
        confirmationDiscardCheckbox = confirmationDiscardRow.querySelector('input');

        confirmationRestoreRow = confirmationOption('content-history-confirm-restore', text().confirmRestore);
        confirmationRestoreCheckbox = confirmationRestoreRow.querySelector('input');

        comparisonPreferenceRow = confirmationOption(
            'content-history-hide-comparison-confirmation', text().doNotShowAgain);
        comparisonPreferenceCheckbox = comparisonPreferenceRow.querySelector('input');

        const actions = document.createElement('div');
        actions.className = 'content-history-confirmation-actions';

        const cancel = document.createElement('button');
        cancel.type = 'button';
        cancel.className = 'content-history-confirmation-cancel';
        cancel.textContent = text().cancel;
        cancel.addEventListener('click', function () { resolveConfirmation(false); });

        confirmationButton = document.createElement('button');
        confirmationButton.type = 'button';
        confirmationButton.textContent = text().confirm;
        confirmationButton.disabled = true;
        confirmationButton.addEventListener('click', function () { resolveConfirmation(true); });

        confirmationDiscardCheckbox.addEventListener('change', updateConfirmationButton);
        confirmationRestoreCheckbox.addEventListener('change', updateConfirmationButton);

        actions.append(cancel, confirmationButton);
        body.append(
            confirmationMessage,
            confirmationDiscardRow,
            confirmationRestoreRow,
            comparisonPreferenceRow,
            actions);
        dialog.append(confirmationTitle, body);
        confirmationOverlay.append(dialog);
        document.body.append(confirmationOverlay);
    }

    function confirmationOption(id, labelText) {
        const label = document.createElement('label');
        label.className = 'content-history-confirmation-option';
        label.setAttribute('for', id);

        const checkbox = document.createElement('input');
        checkbox.id = id;
        checkbox.type = 'checkbox';

        const description = document.createElement('span');
        description.textContent = labelText;

        label.append(checkbox, description);
        return label;
    }

    function createLoadingOverlay() {
        loadingOverlay = document.createElement('div');
        loadingOverlay.className = 'content-history-loading-overlay';
        loadingOverlay.hidden = true;
        loadingOverlay.setAttribute('role', 'status');
        loadingOverlay.setAttribute('aria-live', 'polite');

        const panel = document.createElement('section');
        panel.className = 'content-history-loading-panel';

        const title = document.createElement('div');
        title.className = 'content-history-confirmation-title';
        title.textContent = text().restoringTitle;

        const body = document.createElement('div');
        body.className = 'content-history-loading-body';

        const message = document.createElement('p');
        message.textContent = text().restoring;

        const progress = document.createElement('div');
        progress.className = 'content-history-progress';
        progress.setAttribute('aria-hidden', 'true');

        const progressValue = document.createElement('div');
        progressValue.className = 'content-history-progress-value';
        progress.append(progressValue);

        body.append(message, progress);
        panel.append(title, body);
        loadingOverlay.append(panel);
        document.body.append(loadingOverlay);
    }

    function requestRestoreConfirmation(hasUnsavedChanges) {
        confirmationKind = 'restore';
        confirmationTitle.textContent = text().confirmTitle;
        confirmationMessage.hidden = true;
        confirmationDiscardRow.hidden = !hasUnsavedChanges;
        confirmationRestoreRow.hidden = false;
        comparisonPreferenceRow.hidden = true;
        confirmationDiscardCheckbox.checked = !hasUnsavedChanges;
        confirmationRestoreCheckbox.checked = false;
        confirmationButton.textContent = text().confirm;
        confirmationButton.disabled = true;
        confirmationOverlay.hidden = false;
        confirmationRestoreCheckbox.focus();

        return new Promise(function (resolve) {
            confirmationResolver = resolve;
        });
    }

    function requestComparisonConfirmation() {
        if (getComparisonPreference())
            return Promise.resolve(true);

        confirmationKind = 'comparison';
        confirmationTitle.textContent = text().compareConfirmTitle;
        confirmationMessage.textContent = text().compareConfirm;
        confirmationMessage.hidden = false;
        confirmationDiscardRow.hidden = true;
        confirmationRestoreRow.hidden = true;
        comparisonPreferenceRow.hidden = false;
        comparisonPreferenceCheckbox.checked = false;
        confirmationDiscardCheckbox.checked = true;
        confirmationRestoreCheckbox.checked = true;
        confirmationButton.textContent = text().compare;
        confirmationButton.disabled = false;
        confirmationOverlay.hidden = false;
        confirmationButton.focus();

        return new Promise(function (resolve) {
            confirmationResolver = resolve;
        });
    }

    function updateConfirmationButton() {
        confirmationButton.disabled =
            !confirmationDiscardCheckbox.checked || !confirmationRestoreCheckbox.checked;
    }

    function resolveConfirmation(confirmed) {
        confirmationOverlay.hidden = true;

        if (confirmed && confirmationKind === 'comparison' && comparisonPreferenceCheckbox.checked)
            setComparisonPreference();

        confirmationKind = null;

        if (!confirmationResolver)
            return;

        const resolve = confirmationResolver;
        confirmationResolver = null;
        resolve(confirmed);
    }

    function getComparisonPreference() {
        try {
            return localStorage.getItem(comparisonPreferenceKey) === 'true';
        } catch (_) {
            return false;
        }
    }

    function setComparisonPreference() {
        try {
            localStorage.setItem(comparisonPreferenceKey, 'true');
        } catch (_) {
            // The confirmation continues to work when browser storage is unavailable.
        }
    }

    function showLoading() {
        loadingOverlay.hidden = false;
    }

    function hideLoading() {
        loadingOverlay.hidden = true;
    }

    function showStatus(message, error) {
        status.textContent = message || '';
        status.classList.toggle('error', error === true);
    }

    async function request(url, options) {
        options = options || {};
        const headers = Object.assign({
            'Content-Type': 'application/json',
            'language': typeof lang === 'undefined' ? 'en' : lang
        }, options.headers || {});
        const response = await fetch(url, Object.assign({}, options, { headers: headers }));

        if (response.status === 401 && typeof checkAccessToken === 'function')
            checkAccessToken();

        return response;
    }

    async function show() {
        const ctx = context();

        if (!ctx) {
            alert(text().loadFirst);
            return;
        }

        overlay.hidden = false;
        content.replaceChildren();
        showStatus(text().loading);

        try {
            const response = await request(endpoint(ctx) + '/versions');

            if (!response.ok)
                throw new Error('HTTP ' + response.status);

            listResponse = await response.json();
            ctx.version = listResponse.currentVersion;
            showStatus('');
            renderList(ctx);
        } catch (error) {
            console.warn(error);
            showStatus(text().failed, true);
        }
    }

    function hide() {
        overlay.hidden = true;
    }

    function renderList(ctx) {
        content.replaceChildren();

        const currentVersionHeading = document.createElement('h3');
        currentVersionHeading.className = 'content-history-current-version';
        currentVersionHeading.textContent = text().current + ': ' + ctx.version;

        const list = document.createElement('div');
        list.className = 'content-history-list';

        if (!listResponse.items.length) {
            const empty = document.createElement('p');
            empty.textContent = text().empty;
            list.append(empty);
        }

        listResponse.items.forEach(function (item) {
            const row = document.createElement('article');
            row.className = 'content-history-item';

            const information = document.createElement('div');
            const heading = document.createElement('h3');
            heading.className = 'content-history-item-title';
            heading.textContent = text().version + ' ' + item.version + ' — ' + item.title;

            const metadata = document.createElement('div');
            metadata.className = 'content-history-meta';
            const date = new Intl.DateTimeFormat(
                lang === 'fr' ? 'fr-CA' : 'en-CA', {
                dateStyle: 'medium',
                timeStyle: 'short'
            }).format(new Date(item.createdUtc));
            const reason = item.reason === 'BeforeRestore'
                ? text().reasonRestore
                : text().reasonSave;
            metadata.textContent = date + ' · ' + reason;
            information.append(heading, metadata);

            const actions = document.createElement('div');
            actions.className = 'content-history-actions';
            actions.append(
                actionButton(text().compare, function () { compare(ctx, item.version); }),
                actionButton(text().restore, function () { restore(ctx, item.version); }, 'content-history-restore')
            );

            row.append(information, actions);
            list.append(row);
        });

        content.append(currentVersionHeading, list);
    }

    function actionButton(label, action, className) {
        const button = document.createElement('button');
        button.type = 'button';
        button.textContent = label;

        if (className)
            button.classList.add(className);

        button.addEventListener('click', action);
        return button;
    }

    function renderBack(ctx) {
        const button = actionButton(text().back, function () { renderList(ctx); }, 'content-history-back');
        content.prepend(button);
    }

    async function compare(ctx, version) {
        if (!await requestComparisonConfirmation())
            return;

        showStatus(text().loading);

        try {
            const url = endpoint(ctx) + '/compare?fromVersion=' + version + '&toVersion=' + ctx.version;
            const response = await request(url);

            if (!response.ok)
                throw new Error('HTTP ' + response.status);

            const comparison = await response.json();
            const detail = document.createElement('div');
            detail.className = 'content-history-detail';
            const heading = document.createElement('h3');
            heading.textContent =
                text().version + ' ' + comparison.fromVersion + ' → ' +
                text().version + ' ' + comparison.toVersion;
            detail.append(heading);

            if (!comparison.differences.length) {
                const empty = document.createElement('p');
                empty.textContent = text().noDifference;
                detail.append(empty);
            } else {
                const count = document.createElement('p');
                count.textContent = comparison.differences.length + ' ' + text().differences;
                const differences = document.createElement('ul');
                differences.className = 'content-history-differences';

                comparison.differences.forEach(function (difference) {
                    const item = document.createElement('li');
                    const changeKey = difference.change.charAt(0).toLowerCase() + difference.change.slice(1);
                    const changeLabel = text()[changeKey] || difference.change;
                    const icon = document.createElement('img');
                    icon.className = 'content-history-change-icon';
                    icon.src = '../images/revision-' + changeKey + '.svg';
                    icon.alt = changeLabel;
                    icon.title = changeLabel;
                    item.append(icon, document.createTextNode(' ' + difference.path));
                    differences.append(item);
                });

                detail.append(count, differences);
            }

            content.replaceChildren(detail);
            renderBack(ctx);
            showStatus('');
        } catch (error) {
            console.warn(error);
            showStatus(text().failed, true);
        }
    }

    async function restore(ctx, version) {
        if (!await requestRestoreConfirmation(isDirty()))
            return;

        hide();
        showLoading();

        try {
            const response = await request(endpoint(ctx) + '/versions/' + version + '/restore', {
                method: 'POST',
                body: JSON.stringify({ expectedVersion: ctx.version })
            });

            if (response.status === 409) {
                overlay.hidden = false;
                showStatus(text().conflict, true);
                return;
            }

            if (!response.ok)
                throw new Error('HTTP ' + response.status);

            const restoreResponse = await response.json();
            if (!await ctx.reload(restoreResponse.version))
                throw new Error('The restored version could not be loaded.');
        } catch (error) {
            console.warn(error);
            overlay.hidden = false;
            showStatus(text().failed, true);
        } finally {
            hideLoading();
        }
    }

    function bind() {
        if (isBound)
            return;

        isBound = true;
        createDialog();
        const button = document.getElementById('btn-content-history');

        if (!button) {
            isBound = false;
            return;
        }

        button.title = text().button;
        button.setAttribute('aria-label', text().button);
        button.addEventListener('click', function (event) {
            event.stopPropagation();
            show();
        });
    }

    window.initializeContentHistory = bind;
})();
