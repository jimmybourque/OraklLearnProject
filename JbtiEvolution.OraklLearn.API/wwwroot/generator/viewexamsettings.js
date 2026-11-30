var invoicePresentedItems = null;
var invoicePresentedCost = null;


// ----------------------------------------------
// Create the view of the exam settings
// ----------------------------------------------
function renderExamSettings() {

    const container = createUserInputsView('viewQuestionSettings');

    const header = document.createElement('div');
    header.classList.add('view-description');
    header.innerText = translationsbd['viewQuestionSettingsHeader'][lang];
    container.appendChild(header);

    container.appendChild(createInputSelect('selExamLanguage', 'selectExamLanguage', maxWidth = '110px'));
    container.appendChild(createInputSelect('selExamQuestionCount', 'selectExamQuestionCount', maxWidth = '80px'));
    container.appendChild(createInputSelect('selExamCountdownOption', 'selectExamCountdownOption', maxWidth = '140px'));
    container.appendChild(createInputSelect('selExamCountdown', 'selectExamCountdown', maxWidth = '90px'));

    let defaultLanguage = getLocalStorageItem(settingsPrefix1 + 'selLanguage', 'fr');
    container.querySelector('[id="selExamLanguage"]').value = getLocalStorageItem(dataExamSettingsPrefix + 'selExamLanguage', defaultLanguage);

    let defaultQuestionCount = getLocalStorageItem(settingsPrefix1 + 'selExamQuestionCount', '110');
    container.querySelector('[id="selExamQuestionCount"]').value = getLocalStorageItem(dataExamSettingsPrefix + 'selExamQuestionCount', defaultQuestionCount);

    let defaultCountdown = getLocalStorageItem(settingsPrefix1 + 'selExamCountdown', '120');
    container.querySelector('[id="selExamCountdown"]').value = getLocalStorageItem(dataExamSettingsPrefix + 'selExamCountdown', defaultCountdown);
    
    let defaultCountdownOption = getLocalStorageItem(settingsPrefix1 + 'selExamCountdownOption', 'optional');
    container.querySelector('[id="selExamCountdownOption"]').value = getLocalStorageItem(dataExamSettingsPrefix + 'selExamCountdownOption', defaultCountdownOption);

    return container;
}


// ----------------------------------------------
// The data of the exam setting view are written 
// to the local storage.
// ----------------------------------------------
function saveExamSettingsData() {

    localStorage.setItem(dataExamSettingsPrefix + 'selExamLanguage', document.getElementById('selExamLanguage').value);
    localStorage.setItem(dataExamSettingsPrefix + 'selExamCountdown', document.getElementById('selExamCountdown').value);
    localStorage.setItem(dataExamSettingsPrefix + 'selExamQuestionCount', document.getElementById('selExamQuestionCount').value);
    localStorage.setItem(dataExamSettingsPrefix + 'selExamCountdownOption', document.getElementById('selExamCountdownOption').value);
}