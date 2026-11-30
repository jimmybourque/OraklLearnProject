var lastStatusBarSeverity = null;
var clearLastStatusBarErrorId = 0;
var disableAbsoluteId = 0;


// ---------------------------------------------------------------------
// Set the status bar text based on the current UI language.
// Replacements is an array of key-pair values.
// ---------------------------------------------------------------------
function statusbarFromId(id, severity = 'info', optionalText = null, replacements) {

    // Clear previous disableAbsolute timeout if any
    if (disableAbsoluteId != 0) {
        clearTimeout(disableAbsoluteId);
        disableAbsoluteId = 0;
    }

    lastStatusBarSeverity = severity;

    function clearLastStatusBarError() {
        clearLastStatusBarErrorId = 0;

        if (lastStatusBarSeverity === 'error')
            statusbarFromId('statusbarReady');
    }

    // Displays the message within the status bar
    let text = translationsbe[id][lang];

    if (replacements != null) {
        replacements.forEach(keyPair => {
            text = text.replace(keyPair.key, keyPair.value);
        });
    }

    g_elements.statusText.innerText = text;

    if (optionalText != null) {
        g_elements.statusText.innerText += ' [' + optionalText.trim() + ']';
    }

    g_elements.statusText.style.color = severity === 'error' ? 'white' : 'black';
    g_elements.statusText.style.backgroundColor = severity === 'error'
        ? 'darkred'
        : severity === 'warning'
            ? 'darkorange'
            : '#ccc';

    // Clear previous error timeout if needed
    if (clearLastStatusBarErrorId != 0) {
        clearTimeout(clearLastStatusBarErrorId);
        clearLastStatusBarErrorId = 0;
    }

    if (severity === 'error')
        clearLastStatusBarErrorId = setTimeout(clearLastStatusBarError, 10000);

    function disableAbsolute() {
        g_elements.statusText.classList.remove('status-text-overlay');
        g_elements.statusText.style.position = null;
        disableAbsoluteId = 0;
    }

    g_elements.statusText.style.position = null;
    g_elements.statusText.classList.add('status-text-overlay');
    disableAbsoluteId = setTimeout(disableAbsolute, 5000);
}


// ---------------------------------------------------------------------
// Updates the button states within the toolbar
// ---------------------------------------------------------------------
function updateToolBarStates() {

    if (book == null) {

        document.getElementById('editorOptions').style.display = 'none';

        const btnPreview = document.getElementById('btn-preview');
        btnPreview.style.display = 'none';
        btnPreview.style.opacity = 0.5;

        document.querySelectorAll('.enabled-on-editing').forEach(btn => {

            if (btn.id != 'btn-load-book') {
                btn.style.opacity = 0.5;
                btn.disabled = true;
            }
        });

    } if (currentChapterIndex == bookChapterIndex_Quiz) {

        document.getElementById('editorOptions').style.display = 'none';

        document.querySelectorAll('.enabled-on-editing').forEach(btn => {

            if (btn.id != 'btn-load-book' &&
                btn.id != 'btn-info' &&
                btn.id != 'btn-save-book' &&
                btn.id != 'btn-gen-media') {
                btn.style.opacity = g_elements.previewActive ? 0.5 : 1;
                btn.disabled = true;
            }
        });

    } else {

        document.getElementById('editorOptions').style.display = '';

        const btnPreview = document.getElementById('btn-preview');
        btnPreview.style.display = '';
        btnPreview.style.opacity = 1;

        document.querySelectorAll('.enabled-on-editing').forEach(btn => {

            if (btn.id != 'btn-load-book') {
                btn.style.opacity = g_elements.previewActive ? 0.5 : 1;
                btn.disabled = g_elements.previewActive;
            }
        });
    }
}



// ---------------------------------------------------------------------
// Shows the book-informations popup
// ---------------------------------------------------------------------
async function showBookInfoModal() {

    const containerInfo = document.getElementById('settingsContainer');
    containerInfo.innerHTML = '';

    function addValue(keyId, value, copyclip) {

        const lineDiv = document.createElement('div');
        lineDiv.style.marginBottom = '5px';
        containerInfo.appendChild(lineDiv);

        const keyLbl = document.createElement('label');
        keyLbl.classList.add('popup-label');
        keyLbl.innerText = translationsbe[keyId][lang];
        lineDiv.appendChild(keyLbl);

        lineDiv.appendChild(document.createElement('div'))

        const valueLbl = document.createElement('label');
        valueLbl.innerText = value;
        valueLbl.style.userSelect = 'text';
        lineDiv.appendChild(valueLbl);

        if (copyclip) {
            const img = document.createElement('img');
            img.src = '../images/icons8/id-86216-size-16-color-000000-6246cb65.png';
            img.style.marginLeft = '5px';
            img.style.cursor = 'pointer';
            img.addEventListener('click', () =>
                navigator.clipboard.writeText(value)
                    .then(() => statusbarFromId('copiedToClipboard'))
                    .catch(err => statusbarFromId('copiedToClipboardFailed', 'error')));
            lineDiv.appendChild(img);
        }
    }

    addValue('bookTitle', book.title, false);
    addValue('bid', book.bid, true);
    addValue('version', book.version, false);
    addValue('author', book.userId, false);
    addValue('lastUpdate', book.date, false);

    document.getElementById('book-settings-error').innerText = '';

    const modal = document.getElementById('bookInfoModal');
    modal.style.display = 'block';
}


// ----------------------------------------------------------
// Hide/Cancel the book-informations popup
// ----------------------------------------------------------
async function hideBookInfoModal() {

    const modal = document.getElementById('bookInfoModal');
    modal.style.display = 'none';
}


// ----------------------------------------------------------
// Confirms the book-informations popup
// ----------------------------------------------------------
async function confirmBookInfoModal() {

    hideBookInfoModal();

    statusbarFromId('bookSettingsModified');
    markEditorModified();
}


// ---------------------------------------------------------------------
// Marks the book as cached on the service side.
// ---------------------------------------------------------------------
function markBookCached() {

    g_elements.sessionAlert.style.backgroundColor = 'darkgreen';
}


// ---------------------------------------------------------------------
// Marks the book as modified by the user
// ---------------------------------------------------------------------
function markEditorModified() {

    if (currentSectionIndex == bookSectionIndex_Cover)
        book.modified = true;
    else if (currentChapterIndex == bookChapterIndex_Quiz)
        book.sections[currentSectionIndex].quiz.modified = true;
    else
        book.sections[currentSectionIndex].chapters[currentChapterIndex].modified = true;

    g_elements.editingAlert.innerText = translationsbe['alertEditing'][lang];
    g_elements.editingAlert.style.backgroundColor = '#9E5F26';
    g_elements.edited = true;

    g_elements.sessionAlert.style.backgroundColor = '#9E5F26';

    signalSessionCaching();
}


// ---------------------------------------------------------------------
// Marks the book as saved by the user
// ---------------------------------------------------------------------
function markEditorSaved() {

    g_elements.editingAlert.innerText = translationsbe['alertSaved'][lang];
    g_elements.editingAlert.style.backgroundColor = 'darkgreen';
    g_elements.edited = false;
}


// ----------------------------------------------------------
// Shows the popup windows
// ----------------------------------------------------------
function showGenericModal(title, text) {

    document.getElementById('genericModalTitle').innerText = title;
    document.getElementById('genericModalText').innerText = text;
    document.getElementById('genericModal').style.display = 'block';
}


// ----------------------------------------------------------
// Warns the user when the editor viewport is too small.
// ----------------------------------------------------------
function showSmallScreenEditorWarning() {

    const storageKey = 'bookeditor.smallScreenEditorWarning.dismissed';

    try {
        if (localStorage.getItem(storageKey) === 'true')
            return;
    } catch {
        // Keep showing the warning when local storage is unavailable.
    }

    showGenericModal(
        translationsbe['smallScreenEditorWarningTitle'][lang],
        translationsbe['smallScreenEditorWarningText'][lang]);

    const container = document.getElementById('genericModalText');
    const option = document.createElement('span');
    option.classList.add('editor-warning-checkbox-container');

    const checkbox = document.createElement('input');
    checkbox.id = 'smallScreenEditorWarningDismiss';
    checkbox.type = 'checkbox';
    checkbox.classList.add('editor-warning-checkbox');
    checkbox.addEventListener('change', () => {
        if (!checkbox.checked)
            return;

        try {
            localStorage.setItem(storageKey, 'true');
        } catch {
            // Ignore local storage failures; the modal can still be closed.
        }
    });

    const label = document.createElement('label');
    label.setAttribute('for', checkbox.id);
    label.innerText = translationsbe['smallScreenEditorWarningDontRemind'][lang];

    option.appendChild(checkbox);
    option.appendChild(label);
    container.appendChild(option);
}


// ----------------------------------------------------------
// Closes the popup windows
// ----------------------------------------------------------
function closeGenericModal() {

    document.getElementById('genericModal').style.display = 'none';
}


// ----------------------------------------------------------
// Add a select control with options according to the language definition.
// ----------------------------------------------------------
function addOptionSelect(container, name, language, defaultValue, descriptionIndex) {

    container.innerText = '';
    container.className = 'popupOptionContainer';

    const label = document.createElement('div');
    label.classList.add('popupOptionlabel');
    label.innerText = language.label[lang];
    container.appendChild(label);

    const desc = document.createElement('div');
    desc.classList.add('popupOptionDescription');
    desc.innerText = language.description[descriptionIndex][lang];
    container.appendChild(desc);

    const select = document.createElement('select');
    select.classList.add('popupOptionBottom');
    select.id = name;
    container.appendChild(select);

    language.options.forEach((item, index) => {

        const option = document.createElement('option');
        option.value = item.value;
        option.innerText = item[lang];
        select.appendChild(option);
    });


    // Set default value
    let savedValue = localStorage.getItem(dataBookEditor + name);
    select.value = savedValue != null && savedValue != '' ? savedValue : defaultValue;

    select.dispatchEvent(new Event('change'));
}


// ----------------------------------------------------------
// Retrieve the list of active indicator catalogs specified 
// in the user settings.
// ----------------------------------------------------------
function getActiveCatalogs() {

    let list = [];

    translationsbe['kpiCatalogs'].filter(c => c.value != 'All').forEach(catalog => {

        let isActive = getLocalStorageItem(dataBookEditor + catalog.value, 'true') == 'true';

        if (isActive)
            list.push(catalog.value);
    });

    return list;
}


// ----------------------------------------------------------
// Simply notify the user that the book has an invalid structure.
// ----------------------------------------------------------
function warnBookIsInvalid() {

    showGenericModal(translationsbe['bookHasInvalidDataHeader'][lang], translationsbe['bookHasInvalidData'][lang]);
}
