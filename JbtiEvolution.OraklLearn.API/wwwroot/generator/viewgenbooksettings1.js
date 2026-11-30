// ----------------------------------------------
// Create the view related to the book level settings.
// ----------------------------------------------
function renderBookSettings() {

    const container = createUserInputsView('viewBookOptions');

    container.appendChild(createInputSelect('selPerspective', 'selectPerspective', maxWidth = '120px'));
    container.appendChild(createInputSelect('selSkill', 'selectSkill', maxWidth = '140px'));
    container.appendChild(createInputSelect('selLanguage', 'selectLanguage', maxWidth = '120px'));
    container.appendChild(createInputCheckbox('chkBookImage', 'checkboxBookImage', width = '250px', isZone = true));

    // Restore the last context values from the local storage.
    container.querySelector('[id="selPerspective"]').value = getLocalStorageItem(dataBookPrefix1 + 'selPerspective', 'neutral');

    if (container.querySelector('[id="selPerspective"]').value == '')
        container.querySelector('[id="selPerspective"]').value = 'neutral';


    container.querySelector('[id="selSkill"]').value = getLocalStorageItem(dataBookPrefix1 + 'selSkill', 'intermediate');

    if (container.querySelector('[id="selSkill"]').value == '')
        container.querySelector('[id="selSkill"]').value = 'intermediate'


    let defaultLanguage = getLocalStorageItem(settingsPrefix1 + 'selLanguage', 'fr');
    container.querySelector('[id="selLanguage"]').value = getLocalStorageItem(dataBookPrefix1 + 'selLanguage', defaultLanguage);

    if (container.querySelector('[id="selLanguage"]').value == '')
        container.querySelector('[id="selLanguage"]').value = 'fr';


    let defaultBookImage = getLocalStorageItem(settingsPrefix1 + 'chkBookImage', 'false');
    container.querySelector('[id="chkBookImage"]').checked = getLocalStorageItem(dataBookPrefix1 + 'chkBookImage', defaultBookImage) == 'true';

    return container;
}


// ----------------------------------------------
// The data of the book setting view are written 
// to the local storage.
// ----------------------------------------------
function saveBookSettingsData() {

    localStorage.setItem(dataBookPrefix1 + 'selPerspective', document.getElementById('selPerspective').value);
    localStorage.setItem(dataBookPrefix1 + 'selSkill', document.getElementById('selSkill').value);
    localStorage.setItem(dataBookPrefix1 + 'selLanguage', document.getElementById('selLanguage').value);
    localStorage.setItem(dataBookPrefix1 + 'chkBookImage', document.getElementById('chkBookImage').checked);
}


// ----------------------------------------------
// Values are updated from the data object. Used 
// when the data is retrieved from the remote service.
// ----------------------------------------------
function saveBookSettingsFromObject(data) {

    localStorage.setItem(dataBookPrefix1 + 'selPerspective', data.perspective);
    localStorage.setItem(dataBookPrefix1 + 'selSkill', data.skill);
    localStorage.setItem(dataBookPrefix1 + 'selLanguage', data.language);
    localStorage.setItem(dataBookPrefix1 + 'chkBookImage', data.bookImageEnabled);
}


// ----------------------------------------------
// When initiating a deeper book generation transaction,
// we overwrite these values with the referenced book title.
// Note that these values are not mandatory; they are
// provided only for DTO policies that require values
// for these properties.
// ----------------------------------------------
function saveGenBookDeeperUserInputs() {

    let text = existingBookStructure.title + ' - ' + existingBookFragment

    localStorage.setItem(dataPrefixTopic + 'txtSubject', text);
    localStorage.setItem(dataPrefixTopic + 'txtKeywords', text);
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validBookSettingsData() {

    return true;
}


// ----------------------------------------------
// Create the view related to the chapter level settings.
// ----------------------------------------------
function renderChapterSettings() {

    const container = createUserInputsView('viewBookChaptersOptions');

    container.appendChild(createInputNumeric('numChapterCount', 'numericChapterCount', width = '120px', min = 5, max = 40));
    container.appendChild(createInputSelect('selVerbosity', 'selectVerbosity', maxWidth = '120px'));
    container.appendChild(createInputCheckbox('chkChapterImages', 'checkboxChapterImages', width = '200px', isZone = true));
    container.appendChild(createInputCheckbox('chkQuiz', 'checkboxQuiz', width = '200px'));
    container.appendChild(createInputCheckbox('chkSource', 'checkboxSource', width = '200px'));

    // Restore the last context values from the local storage.
    container.querySelector('[id="numChapterCount"]').value = getLocalStorageItem(dataBookPrefix1 + 'numChapterCount', 20);

    container.querySelector('[id="selVerbosity"]').value = getLocalStorageItem(dataBookPrefix1 + 'selVerbosity', 2);

    if (container.querySelector('[id="selVerbosity"]').value == '')
        container.querySelector('[id="selVerbosity"]').value = '2';

    let defaultChapterImage = getLocalStorageItem(settingsPrefix1 + 'chkChapterImage', 'false ');
    container.querySelector('[id="chkChapterImages"]').checked = getLocalStorageItem(dataBookPrefix1 + 'chkChapterImages', defaultChapterImage) == 'true';

    let defaultQuiz = getLocalStorageItem(settingsPrefix1 + 'chkSectionQuiz', 'true');
    container.querySelector('[id="chkQuiz"]').checked = getLocalStorageItem(dataBookPrefix1 + 'chkQuiz', defaultQuiz) == 'true';

    let defaultSource = getLocalStorageItem(settingsPrefix1 + 'chkChapterExternalReference', 'true');
    container.querySelector('[id="chkSource"]').checked = getLocalStorageItem(dataBookPrefix1 + 'chkSource', defaultSource) == 'true';

    return container;
}


// ----------------------------------------------
// The data of the chapter setting view are written 
// to the local storage.
// ----------------------------------------------
function saveChapterSettingsData() {

    localStorage.setItem(dataBookPrefix1 + 'numChapterCount', document.getElementById('numChapterCount').value);
    localStorage.setItem(dataBookPrefix1 + 'selVerbosity', document.getElementById('selVerbosity').value);
    localStorage.setItem(dataBookPrefix1 + 'chkChapterImages', document.getElementById('chkChapterImages').checked);
    localStorage.setItem(dataBookPrefix1 + 'chkQuiz', document.getElementById('chkQuiz').checked);
    localStorage.setItem(dataBookPrefix1 + 'chkSource', document.getElementById('chkSource').checked);
}


// ----------------------------------------------
// Values are updated from the data object. Used 
// when the data is retrieved from the remote service.
// ----------------------------------------------
function saveChapterSettingsFromObject(data) {

    localStorage.setItem(dataBookPrefix1 + 'numChapterCount', data.chapterCount);
    localStorage.setItem(dataBookPrefix1 + 'selVerbosity', data.verbosity);
    localStorage.setItem(dataBookPrefix1 + 'chkChapterImages', data.chapterImageEnabled);
    localStorage.setItem(dataBookPrefix1 + 'chkQuiz', data.quizEnabled);
    localStorage.setItem(dataBookPrefix1 + 'chkSource', data.sourceEnabled);
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validChapterSettingsData() {


    let isValid = true;
    let chapterCount = document.getElementById('numChapterCount');

    if (chapterCount.value < 5 || chapterCount.value > 40) {

        chapterCount.focus();
        chapterCount.scrollIntoView({ behavior: "smooth", block: "center" });

        let error = translationsbd['chapterCountValue'][lang].replace('{min}', 5).replace('{max}', 40);
        markInputInvalid([chapterCount], error);
        isValid = false;
    } else {
        markInputValid([chapterCount]);
    }

    return isValid;
}
