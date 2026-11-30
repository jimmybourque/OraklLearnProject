// ----------------------------------------------
// Creates the view settings related to the 
// regeneration of the media book.
// ----------------------------------------------
function renderRegenMediaBookSettings(params) {

    const container = createUserInputsView('viewMediaOptions');

    container.appendChild(createInputCheckbox('chkBookImage', 'checkboxBookMissingImage', width = '250px', isZone = true));
    container.appendChild(createInputCheckbox('chkChapterImages', 'checkboxChapterMissingImages', width = '200px', isZone = true));

    container.appendChild(createInputCheckbox('chkAudioBook', 'checkboxAudioBook', width = '200px', isZone = true));
    container.appendChild(createInputSelect('selVoice', 'selectVoice', maxWidth = '120px'));

    // Restore the last context values from the local storage.
    let defaultBookImage = getLocalStorageItem(dataBookRegenPrefix + 'chkBookImage', 'false');
    container.querySelector('[id="chkBookImage"]').checked = getLocalStorageItem(dataBookRegenPrefix + 'chkBookImage', defaultBookImage) == 'true';

    let defaultChapterImage = getLocalStorageItem(dataBookRegenPrefix + 'chkChapterImage', 'false ');
    container.querySelector('[id="chkChapterImages"]').checked = getLocalStorageItem(dataBookRegenPrefix + 'chkChapterImages', defaultChapterImage) == 'true';

    let defaultAudio = getLocalStorageItem(dataBookRegenPrefix + 'chkAudioBook', 'false');
    container.querySelector('[id="chkAudioBook"]').checked = getLocalStorageItem(dataBookRegenPrefix + 'chkAudioBook', defaultAudio) == 'true';

    let defaultVoice = getLocalStorageItem(dataBookRegenPrefix + 'selVoice', 'female');
    container.querySelector('[id="selVoice"]').value = getLocalStorageItem(dataBookRegenPrefix + 'selVoice', defaultVoice);

    return container;
}


// ----------------------------------------------
// The data of the media book setting view are 
// written to the local storage.
// ----------------------------------------------
function saveMediaBookSettingsData() {

    localStorage.setItem(dataBookRegenPrefix + 'chkBookImage', document.getElementById('chkBookImage').checked);
    localStorage.setItem(dataBookRegenPrefix + 'chkChapterImages', document.getElementById('chkChapterImages').checked);

    localStorage.setItem(dataBookRegenPrefix + 'chkAudioBook', document.getElementById('chkAudioBook').checked);
    localStorage.setItem(dataBookRegenPrefix + 'selVoice', document.getElementById('selVoice').value);
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validMediaBookSettingsData() {

    return true;
}