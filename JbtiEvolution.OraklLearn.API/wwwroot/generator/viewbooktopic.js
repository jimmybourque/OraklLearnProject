// ----------------------------------------------
// Create the view related to the book topic and 
// keywords that will be used to generate the book.
// ----------------------------------------------
function renderBookTopic() {

    const container = createUserInputsView('viewBookTopicOptions');

    container.appendChild(createInputTextarea('txtSubject', 'textareaSubject', maxWidth = '500px', maxLength = 130, height = '70px'));
    container.appendChild(createInputTextarea('txtKeywords', 'textareaKeywords', maxWidth = '500px', maxLength = 170, height = '70px'));

    // Restore the last context values from the local storage.
    container.querySelector('[id="txtSubject"]').value = getLocalStorageItem(dataPrefixTopic + 'txtSubject', '');
    container.querySelector('[id="txtKeywords"]').value = getLocalStorageItem(dataPrefixTopic + 'txtKeywords', '');

    return container;
}


// ----------------------------------------------
// The data of the book topic and keywords view 
// are written to the local storage.
// ----------------------------------------------
function saveBookTopicData() {

    localStorage.setItem(dataPrefixTopic + 'txtSubject', document.getElementById('txtSubject').value);
    localStorage.setItem(dataPrefixTopic + 'txtKeywords', document.getElementById('txtKeywords').value);
}


// ----------------------------------------------
// Values are updated from the data object. Used 
// when the data is retrieved from the remote service.
// ----------------------------------------------
function saveBookTopicFromObject(data) {

    localStorage.setItem(dataPrefixTopic + 'txtSubject', data.subject);
    localStorage.setItem(dataPrefixTopic + 'txtKeywords', data.keywords);
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validBookTopicData() {

    let isValid = true;
    let subject = document.getElementById('txtSubject');
    let keywords = document.getElementById('txtKeywords');

    if (keywords.value.length < 20 || keywords.value.length > 170) {

        keywords.focus();
        keywords.scrollIntoView({ behavior: "smooth", block: "center" });

        let error = translationsbd['fillAtLeastChars'][lang].replace('{min}', 20)
        markInputInvalid([keywords], error);

        isValid = false;
    } else {
        markInputValid([keywords]);
    }

    if (subject.value.length < 20 || subject.value.length > 130) {

        subject.focus();
        subject.scrollIntoView({ behavior: "smooth", block: "center" });

        let error = translationsbd['fillAtLeastChars'][lang].replace('{min}', 20)
        markInputInvalid([subject], error);

        isValid = false;
    } else {
        markInputValid([subject]);
    }

    return isValid;
}