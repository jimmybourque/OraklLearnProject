// ----------------------------------------------------------
// Load data after all files are loaded
// ----------------------------------------------------------
window.addEventListener("load", function () {

    (async () => {

        setLanguage();

        switchLanguage();
        buildTopMenu('settings');

        await loadAccount();

        loadSettings();

        await loadUserProfile();
        document.getElementById('txtTokens').innerText = profile.finance.credits;
    })();
});


// ----------------------------------------------------------
// Set translated texts to the UI
// ----------------------------------------------------------
function setLanguage() {

    const savedLanguage = localStorage.getItem(settingsPrefix1 + 'selLanguage')?.trim().toLowerCase();
    lang = savedLanguage === 'fr' || savedLanguage === 'en' ? savedLanguage : 'en';

    setGeneralLanguage();
    setBookGenLanguage();
    setExamLanguage();
    setKpiLanguage();

    const saveButton = document.getElementById('btnSave');
    saveButton.innerText = translationsst['saveButton'][lang];

    // When a user control is modified, enable the save button
    document.querySelectorAll('input, select').forEach(input => {
        input.addEventListener('change', () => saveButton.disabled = false);
    })

    saveButton.disabled = true;
};


// ----------------------------------------------------------
// Set translated texts to the UI
// ----------------------------------------------------------
function setGeneralLanguage() {

    document.getElementById('optionsGeneralHeader').innerText = translationsst['general'].header[lang];
    document.getElementById('lblUserName').innerText = translationsst['general'].userName[lang];

    // User code
    document.getElementById('lblUserIdHeader').innerText = translationsst['userId'].header[lang];
    document.getElementById('lblUserIdDesc').innerText = translationsst['userId'].description[lang];
    document.getElementById('lblUserIdNote').innerText = translationsst['userId'].note[lang];
    document.getElementById('lblSendEmail').innerText = translationsst['userId'].sendMail[lang];

    // Credits
    document.getElementById('lblIntelliniumHeader').innerText = translationsst['intellinium'].header[lang];
    document.getElementById('lblIntelliniumDesc').innerText = translationsst['intellinium'].description[lang];

    // Language
    document.getElementById('lblLanguageHeader').innerText = translationsst['language'].header[lang];
    document.getElementById('lblLanguageDesc').innerText = translationsst['language'].description[lang];

    const language = document.getElementById('selLanguage');
    translationsbd['selectLanguage'].options[lang].forEach(keyValue => {

        const option = document.createElement('option');
        option.value = keyValue[0];
        option.text = keyValue[1];
        language.appendChild(option);
    });

}


// ----------------------------------------------------------
// Set translated texts to the UI
// ----------------------------------------------------------
function setBookGenLanguage() {

    document.getElementById('optionsBookGenHeader').innerText = translationsst['bookGenerator'].header[lang];
    document.getElementById('optionsBookGenDesc').innerText = translationsst['bookGenerator'].description[lang];

    // Book
    document.getElementById('lblBookHeader').innerText = translationsst['book'].header[lang];
    document.getElementById('lblBookDescription').innerText = translationsst['book'].description[lang];
    document.getElementById('lblBookImage').innerText = translationsst['book'].image[lang];
    document.getElementById('lblAudioBook').innerText = translationsst['book'].audio[lang];

    const voices = document.getElementById('selVoice');
    translationsbd['selectVoice'].options[lang].forEach(keyValue => {

        const option = document.createElement('option');
        option.value = keyValue[0] != '' ? keyValue[0] : keyValue[1];
        option.text = keyValue[2];
        voices.appendChild(option);
    });

    // Chapter
    document.getElementById('lblChapterHeader').innerText = translationsst['chapter'].header[lang];
    document.getElementById('lblChapterDescription').innerText = translationsst['chapter'].description[lang];
    document.getElementById('lblChapterImage').innerText = translationsst['chapter'].image[lang];
    document.getElementById('lblChapterExternalReference').innerText = translationsst['chapter'].externalReferences[lang];
    document.getElementById('lblSectionQuiz').innerText = translationsst['book'].quiz[lang];

    // Filters
    document.getElementById('lblFiltersHeader').innerText = translationsst['filters'].header[lang];
    document.getElementById('lblFiltersDescription').innerText = translationsst['filters'].description[lang];
    document.getElementById('lblFilterLocation').innerText = translationsbd['textFilterLocation'].label[lang];
    document.getElementById('lblFilterPeriod').innerText = translationsbd['textFilterPeriod'].label[lang];
    document.getElementById('lblFilterJob').innerText = translationsbd['textFilterJob'].label[lang];
}


// ----------------------------------------------------------
// Set translated texts to the UI
// ----------------------------------------------------------
function setExamLanguage() {

    document.getElementById('optionsExamGenHeader').innerText = translationsst['examGenerator'].header[lang];

    document.getElementById('lblExamQuestionCountLabel').innerText = translationsst['examQuestionCount'].header[lang];
    document.getElementById('lblExamQuestionCountDesc').innerText = translationsst['examQuestionCount'].description[lang];

    const questionCount = document.getElementById('selExamQuestionCount');
    translationsbd['selectExamQuestionCount'].options[lang].forEach(keyValue => {

        const option = document.createElement('option');
        option.value = keyValue[0];
        option.text = keyValue[1];
        questionCount.appendChild(option);
    });

    document.getElementById('lblExamQuestionTypesLabel').innerText = translationsst['questionTypes'].header[lang];
    document.getElementById('lblExamQuestionTypesDesc').innerText = translationsst['questionTypes'].description[lang];

    document.getElementById('lblExamEasyQuestions').innerText = translationsst['questionTypes'].easy[lang];
    document.getElementById('lblExamModeratedQuestions').innerText = translationsst['questionTypes'].moderated[lang];
    document.getElementById('lblExamHardQuestions').innerText = translationsst['questionTypes'].hard[lang];

    document.getElementById('lblExamCountdownLabel').innerText = translationsst['examCountdown'].header[lang];
    document.getElementById('lblExamCountdownDesc').innerText = translationsst['examCountdown'].description[lang];

    const countdownOptions = document.getElementById('selExamCountdownOption');
    translationsbd['selectExamCountdownOption'].options[lang].forEach(keyValue => {

        const option = document.createElement('option');
        option.value = keyValue[0];
        option.text = keyValue[1];
        countdownOptions.appendChild(option);
    });

    const countdownTimes = document.getElementById('selExamCountdown');
    translationsbd['selectExamCountdown'].options[lang].forEach(keyValue => {

        const option = document.createElement('option');
        option.value = keyValue[0];
        option.text = keyValue[1];
        countdownTimes.appendChild(option);
    });
}


// ----------------------------------------------------------
// Set translated texts to the UI
// ----------------------------------------------------------
function setKpiLanguage() {

    document.getElementById('optionsKpiHeader').innerText = translationsst['kpi'].header[lang];
    document.getElementById('optionsKpiDesc').innerText = translationsst['kpi'].description[lang];

    document.getElementById('lblKpiCategoryLabel').innerText = translationsst['kpiCategories'].header[lang];
    document.getElementById('lblKpiCategoryDesc').innerText = translationsst['kpiCategories'].description[lang];

    const container = document.getElementById('kpiCategories');

    translationsbe['kpiCatalogs'].filter(c => c.value != 'All').forEach(catalog => {

        const categoryOption = document.createElement('div');
        categoryOption.classList.add('checkbox-container');
        container.appendChild(categoryOption);

        const checkbox = document.createElement('input');
        checkbox.id = `kpi-category-${catalog.value}`;
        checkbox.type = 'checkbox';
        checkbox.setAttribute('data-category', catalog.value);
        categoryOption.appendChild(checkbox);

        const label = document.createElement('label');
        label.innerText = catalog[lang];
        label.htmlFor = checkbox.id;
        categoryOption.appendChild(label);

        const description = document.createElement('label');
        description.innerText = catalog['desc_' + lang];
        description.htmlFor = checkbox.id;
        description.className = 'description';
        description.style.marginBottom = '8px';
        container.appendChild(description);
    });
}


// ----------------------------------------------------------
// Load the user settings from the local storage
// ----------------------------------------------------------
async function loadSettings() {

    // General
    document.getElementById('txtUserName').value = getAccount().name;
    document.getElementById('txtEmail').value = getAccount().email;
    document.getElementById('chkSendEmail').checked = getLocalStorageItem(settingsPrefix1 + 'chkSendEmail', 'true') == 'true';
    document.getElementById('selLanguage').value = getLocalStorageItem(settingsPrefix1 + 'selLanguage', lang);

    // Book
    document.getElementById('chkAudioBook').checked = getLocalStorageItem(settingsPrefix1 + 'chkAudioBook', 'true') == 'true';
    document.getElementById('selVoice').value = getLocalStorageItem(settingsPrefix1 + 'selVoice', 'female');
    document.getElementById('chkBookImage').checked = getLocalStorageItem(settingsPrefix1 + 'chkBookImage', 'false') == 'true';

    // Chapter
    document.getElementById('chkChapterImage').checked = getLocalStorageItem(settingsPrefix1 + 'chkChapterImage', 'false') == 'true';
    document.getElementById('chkChapterExternalReference').checked = getLocalStorageItem(settingsPrefix1 + 'chkChapterExternalReference', 'true') == 'true';
    document.getElementById('chkSectionQuiz').checked = getLocalStorageItem(settingsPrefix1 + 'chkSectionQuiz', 'true') == 'true';

    // Filters
    document.getElementById('txtFilterLocation').value = getLocalStorageItem(settingsPrefix1 + 'txtFilterLocation', '');
    document.getElementById('txtFilterPeriod').value = getLocalStorageItem(settingsPrefix1 + 'txtFilterPeriod', '');
    document.getElementById('txtFilterJob').value = getLocalStorageItem(settingsPrefix1 + 'txtFilterJob', '');

    // Exam
    document.getElementById('chkExamEasyQuestions').checked = getLocalStorageItem(settingsPrefix1 + 'chkExamEasyQuestions', 'true') == 'true';
    document.getElementById('chkExamModeratedQuestions').checked = getLocalStorageItem(settingsPrefix1 + 'chkExamModeratedQuestions', 'true') == 'true';
    document.getElementById('chkExamHardQuestions').checked = getLocalStorageItem(settingsPrefix1 + 'chkExamHardQuestions', 'false') == 'true';
    document.getElementById('selExamQuestionCount').value = getLocalStorageItem(settingsPrefix1 + 'selExamQuestionCount', '60');
    document.getElementById('selExamCountdownOption').value = getLocalStorageItem(settingsPrefix1 + 'selExamCountdownOption', 'optional');
    document.getElementById('selExamCountdown').value = getLocalStorageItem(settingsPrefix1 + 'selExamCountdown', '120');

    // Kpi
    document.getElementById('kpiCategories').querySelectorAll('input[type="checkbox"]').forEach(input => {

        let category = input.getAttribute('data-category');
        input.checked = getLocalStorageItem(dataBookEditor + category, 'true') == 'true';
    });
}


// ----------------------------------------------------------
// Save the user settings to the local storage
// ----------------------------------------------------------
async function saveSettings() {

    // General
    localStorage.setItem(settingsPrefix1 + 'chkSendEmail', document.getElementById('chkSendEmail').checked);
    localStorage.setItem(settingsPrefix1 + 'selLanguage', document.getElementById('selLanguage').value);

    // Book
    localStorage.setItem(settingsPrefix1 + 'chkAudioBook', document.getElementById('chkAudioBook').checked);
    localStorage.setItem(settingsPrefix1 + 'selVoice', document.getElementById('selVoice').value);
    localStorage.setItem(settingsPrefix1 + 'chkSectionQuiz', document.getElementById('chkSectionQuiz').checked);

    // Chapter
    localStorage.setItem(settingsPrefix1 + 'chkBookImage', document.getElementById('chkBookImage').checked);
    localStorage.setItem(settingsPrefix1 + 'chkChapterImage', document.getElementById('chkChapterImage').checked);
    localStorage.setItem(settingsPrefix1 + 'chkChapterExternalReference', document.getElementById('chkChapterExternalReference').checked);

    // Filters
    localStorage.setItem(settingsPrefix1 + 'txtFilterLocation', document.getElementById('txtFilterLocation').value);
    localStorage.setItem(settingsPrefix1 + 'txtFilterPeriod', document.getElementById('txtFilterPeriod').value);
    localStorage.setItem(settingsPrefix1 + 'txtFilterJob', document.getElementById('txtFilterJob').value);

    // Exam    
    localStorage.setItem(settingsPrefix1 + 'chkExamEasyQuestions', document.getElementById('chkExamEasyQuestions').checked);
    localStorage.setItem(settingsPrefix1 + 'chkExamModeratedQuestions', document.getElementById('chkExamModeratedQuestions').checked);
    localStorage.setItem(settingsPrefix1 + 'chkExamHardQuestions', document.getElementById('chkExamHardQuestions').checked);
    localStorage.setItem(settingsPrefix1 + 'selExamQuestionCount', document.getElementById('selExamQuestionCount').value);
    localStorage.setItem(settingsPrefix1 + 'selExamCountdownOption', document.getElementById('selExamCountdownOption').value);
    localStorage.setItem(settingsPrefix1 + 'selExamCountdown', document.getElementById('selExamCountdown').value);

    // Kpi
    document.getElementById('kpiCategories').querySelectorAll('input[type="checkbox"]').forEach(input => {
        let category = input.getAttribute('data-category');
        console.log(category);
        localStorage.setItem(dataBookEditor + category, input.checked);
    });

    document.getElementById('btnSave').disabled = true;
    window.location.href = 'index.html';
}
