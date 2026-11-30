// ----------------------------------------------
// Create the view related to the audio feature.
// ----------------------------------------------
function renderBookAudioSettings() {

    const container = createUserInputsView('viewBookAudioOptions');

    container.appendChild(createInputCheckbox('chkAudioBook', 'checkboxAudioBook', width = '200px', isZone = true));
    container.appendChild(createInputSelect('selVoice', 'selectVoice', maxWidth = '120px'));

    // Restore the last context values from the local storage.
    let defaultAudio = getLocalStorageItem(settingsPrefix1 + 'chkAudioBook', 'false');
    container.querySelector('[id="chkAudioBook"]').checked = getLocalStorageItem(dataBookPrefix2 + 'chkAudioBook', defaultAudio) == 'true';

    let defaultVoice = getLocalStorageItem(settingsPrefix1 + 'selVoice', 'female');
    container.querySelector('[id="selVoice"]').value = getLocalStorageItem(dataBookPrefix2 + 'selVoice', defaultVoice);

    return container;
}


// ----------------------------------------------
// The data of the book audio setting view are 
// written to the local storage.
// ----------------------------------------------
function saveBookAudioSettingsData() {

    localStorage.setItem(dataBookPrefix2 + 'chkAudioBook', document.getElementById('chkAudioBook').checked);
    localStorage.setItem(dataBookPrefix2 + 'selVoice', document.getElementById('selVoice').value);
}


// ----------------------------------------------
// Values are updated from the data object. Used 
// when the data is retrieved from the remote service.
// ----------------------------------------------
function saveBookAudioSettingsFromObject(data) {

    localStorage.setItem(dataBookPrefix2 + 'chkAudioBook', data.audioEnabled);
    localStorage.setItem(dataBookPrefix2 + 'selVoice', data.voice);
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validBookAudioSettingsData() {

    return true;
}



// ----------------------------------------------
// Create the view related to the additional 
// context to provide a better scope of content.
// ----------------------------------------------
function renderBookContextSettings() {

    const container = createUserInputsView('viewBookContextOptions');

    container.appendChild(createInputText('txtFilterLocation', 'textFilterLocation', maxWidth = '380px', maxLength = 40));
    container.appendChild(createInputText('txtFilterPeriod', 'textFilterPeriod', maxWidth = '380px', maxLength = 35));
    container.appendChild(createInputText('txtFilterJob', 'textFilterJob', maxWidth = '380px', maxLength = 35));
    container.appendChild(createInputSelect('selFilterAudience', 'selectFilterAudience', maxWidth = '450px'));

    // Restore the last context values from the local storage.
    let defaultLocation = getLocalStorageItem(settingsPrefix1 + 'txtFilterLocation', '');
    container.querySelector('[id="txtFilterLocation"]').value = getLocalStorageItem(dataBookPrefix2 + 'txtFilterLocation', defaultLocation);

    let defaultPeriod = getLocalStorageItem(settingsPrefix1 + 'txtFilterPeriod', '');
    container.querySelector('[id="txtFilterPeriod"]').value = getLocalStorageItem(dataBookPrefix2 + 'txtFilterPeriod', defaultPeriod);

    let defaultJob = getLocalStorageItem(settingsPrefix1 + 'txtFilterJob', '');
    container.querySelector('[id="txtFilterJob"]').value = getLocalStorageItem(dataBookPrefix2 + 'txtFilterJob', defaultJob);

    container.querySelector('[id="selFilterAudience"]').value = getLocalStorageItem(dataBookPrefix2 + 'selFilterAudience', '');

    return container;
}


// ----------------------------------------------
// The data of the book audio setting view are 
// written to the local storage.
// ----------------------------------------------
function saveBookContextSettingsData() {

    localStorage.setItem(dataBookPrefix2 + 'txtFilterLocation', document.getElementById('txtFilterLocation').value);
    localStorage.setItem(dataBookPrefix2 + 'txtFilterPeriod', document.getElementById('txtFilterPeriod').value);
    localStorage.setItem(dataBookPrefix2 + 'txtFilterJob', document.getElementById('txtFilterJob').value);
    localStorage.setItem(dataBookPrefix2 + 'selFilterAudience', document.getElementById('selFilterAudience').value);
}


// ----------------------------------------------
// Values are updated from the data object. Used 
// when the data is retrieved from the remote service.
// ----------------------------------------------
function saveBookContextSettingsFromObject(data) {

    // When generating an exam, constraints are not specified.
    if (data.constraints) {

        localStorage.setItem(dataBookPrefix2 + 'txtFilterLocation', data.constraints.location);
        localStorage.setItem(dataBookPrefix2 + 'txtFilterPeriod', data.constraints.period);
        localStorage.setItem(dataBookPrefix2 + 'txtFilterJob', data.constraints.job);
        localStorage.setItem(dataBookPrefix2 + 'selFilterAudience', data.constraints.audience);
    }
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validBookContextSettingsData() {

    let isValid = true;

    function validLength(input, min) {

        if (input.value.length != 0 && input.value.length < min) {

            input.focus();
            input.scrollIntoView({ behavior: "smooth", block: "center" });

            let error = translationsbd['fillAtLeastChars'][lang].replace('{min}', min)
            markInputInvalid([input], error);

            isValid = false;
        } else {
            markInputValid([input]);
        }
    }

    validLength(document.getElementById('selFilterAudience'), 5);
    validLength(document.getElementById('txtFilterJob'), 4);
    validLength(document.getElementById('txtFilterPeriod'), 2);
    validLength(document.getElementById('txtFilterLocation'), 5);

    return isValid;
}