// ----------------------------------------------------------
// Set the schema with customized user language
// ----------------------------------------------------------
function setSchemaQuestionFindError(schema) {

    schema.affirmation.label = translationse['findErrorCorrectedStatementLabel'][lang];

    schema.answers.range.label = translationse['choices'][lang];
    schema.answers.answerText.label = translationse['findErrorCorrectWord'][lang];
    schema.answers.reference.label = translationse['findErrorIncorrectWord'][lang];
    schema.answers.phrase.label = translationse['findErrorCorrectedStatement'][lang];
    schema.answers.isValid.label = translationse['choice'][lang];
}


// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionFindErrorEditor(questionData, questionWrapper, questionIndex, kindTitle) {

    kindTitle.innerText = translationse['findErrorTitle'][lang];

    const headerDiv = document.createElement('div');
    headerDiv.classList.add('editLabel');
    headerDiv.classList.add("text");
    headerDiv.innerText = translationse['findErrorHeader1'][lang];
    questionWrapper.appendChild(headerDiv);

    const helpDiv = document.createElement('div');
    helpDiv.classList.add('helpLabel');
    helpDiv.classList.add("text");
    helpDiv.style.fontSize = '16px';
    helpDiv.innerText = translationse['findErrorHelp1'][lang];
    questionWrapper.appendChild(helpDiv);

    createAddAnswerButton(questionWrapper, '1px',
        () => {
            if (findErrorPolicy(questionData, 'add')) {
                createFindErrorItem(questionWrapper, questionIndex, questionData);
                findErrorPolicy(questionData, 'edit');
            }
        });

    if (questionData.answers != null)
        questionData.answers.forEach((answerData) =>
            createFindErrorItem(questionWrapper, questionIndex, questionData, answerData));


    // Set the affirmation header
    const affirmationLabel = questionWrapper.querySelector(`[data-id="question-affirmation-label"]`);
    affirmationLabel.innerText = translationse['findErrorCorrectedStatementLabel'][lang];

    const affirmationDiv = questionWrapper.querySelector(`[data-id="question-affirmation"]`);
    affirmationDiv.placeholder = translationse['findErrorIncorrectStatement'][lang];
    affirmationDiv.addEventListener('input', (e) => {
        findErrorPolicy(questionData, 'edit');
        markQuestionToReview(questionData);
    });
}


// ----------------------------------------------------------
// Create an empty or filled an item
// ----------------------------------------------------------
function createFindErrorItem(questionWrapper, questionIndex, questionData, answerData = null) {

    // Creates a new object on adding action
    if (answerData == null) {
        answerData = {
            answerText: '',
            reference: '',
            phrase: '',
            isValid: false,
            eTag: generateTimeETag()
        };

        questionData.answers.push(answerData);
    } else {
        if (!answerData.eTag)
            answerData.eTag = generateTimeETag();
    }


    const answerWrapperContainer = document.createElement('div');
    answerWrapperContainer.classList.add('editionAnswerWrapper');
    answerWrapperContainer.style.backgroundColor = '#eee';
    answerWrapperContainer.style.borderRadius = '5px';
    answerWrapperContainer.style.marginBottom = '5px';
    answerWrapperContainer.style.position = 'relative';
    answerWrapperContainer.style.display = 'block';
    answerWrapperContainer.style.alignItems = 'top';
    insertAnswer(questionWrapper, answerWrapperContainer);


    const radio = document.createElement('input');
    radio.classList.add("answer");
    radio.classList.add("input-isvalid-radio");
    radio.classList.add("user-input");
    radio.classList.add("text");
    radio.type = 'radio';
    radio.style.position = 'absolute';
    radio.style.left = 0;
    radio.style.top = 0;
    radio.name = `question-${questionIndex}`;
    radio.checked = answerData.isValid;
    radio.addEventListener('change', (e) => {
        questionData.answers.forEach((a) => { a.isValid = false; });
        answerData.isValid = radio.checked;
        intruderPolicy(questionData, questionIndex, 'edit');
    });
    answerWrapperContainer.appendChild(radio);


    // Lines container
    const linesContainer = document.createElement('div');
    linesContainer.style.marginLeft = '30px';
    linesContainer.style.marginRight = '22px';
    answerWrapperContainer.appendChild(linesContainer);

    // > line 1
    const answerWrapper1 = document.createElement('div');
    answerWrapper1.classList.add('editionAnswerWrapper');
    answerWrapper1.style.position = 'relative';
    answerWrapper1.style.boxSizing = 'border-box';
    answerWrapper1.style.display = 'flex';
    answerWrapper1.style.alignItems = 'flex-start';
    linesContainer.appendChild(answerWrapper1);

    appendFindErrorIncorrectWord(answerWrapper1, questionData, answerData);
    appendFindErrorCorrectWord(answerWrapper1, questionData, answerData);

    // > line 2
    const answerWrapper2 = document.createElement('div');
    answerWrapper2.classList.add('editionAnswerWrapper');
    answerWrapper2.style.position = 'relative';
    answerWrapper2.style.boxSizing = 'border-box';
    answerWrapper2.style.display = 'flex';
    answerWrapper2.style.alignItems = 'top';
    answerWrapper2.style.marginTop = '-4px';
    answerWrapper2.style.paddingBottom = '2px';
    linesContainer.appendChild(answerWrapper2);

    appendFindErrorCorrectedPhrase(answerWrapper2, questionData, answerData);

    appendRemoveFindErrorButton(questionWrapper, answerWrapperContainer, questionData, answerData);
}


// ----------------------------------------------------------
// Adds the remove answer button
// ----------------------------------------------------------
function appendRemoveFindErrorButton(questionWrapper, wrapper, questionData, answerData) {

    const container = document.createElement('div');
    container.style.position = 'absolute';
    container.style.right = 0;
    container.style.top = 0;
    container.style.marginTop = '4px';
    container.style.marginRight = '3px';

    const removeLine = document.createElement('img');
    removeLine.src = '../images/icons8/id-4887-size-18-color-000000-bb9a3e90.png';
    removeLine.style.cursor = 'pointer';

    // Remove the data object when the user clicks the delete button
    removeLine.addEventListener('click', (e) => {
        if (findErrorPolicy(questionData, 'del')) {
            removeAllEventListeners(removeLine);
            deleteAnswer(questionWrapper, [wrapper], questionData, answerData);
            findErrorPolicy(questionData, 'edit');
        }
    });

    container.appendChild(removeLine);
    wrapper.appendChild(container);
}


// ----------------------------------------------------------
// Creates the incorrect word input (strikelined)
// ----------------------------------------------------------
function appendFindErrorIncorrectWord(wrapper, questionData, answerData) {

    const container = document.createElement('div');
    container.style.width = '100%';
    container.style.display = 'grid';
    container.style.alignItems = 'center';
    container.style.marginTop = '3px';
    wrapper.appendChild(container);

    var updateValue = (value) => {
        answerData.reference = value.trim();
        findErrorPolicy(questionData, 'edit');
    }

    const text = document.createElement('input');
    text.type = 'text';
    text.style.width = '100%';
    text.value = answerData.reference;
    text.style.boxSizing = 'border-box';
    text.classList.add("text");
    text.classList.add("editInput");
    text.classList.add("incorrect");
    text.classList.add("strikeline-text");
    text.placeholder = translationse['findErrorIncorrectWord'][lang];
    text.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    container.appendChild(text);

    addTextReplacement(questionData, container, text,
        `text-review-answer-incorrect-${answerData.eTag}`, updateValue);
}


// ----------------------------------------------------------
// Creates the correct word input
// ----------------------------------------------------------
function appendFindErrorCorrectWord(wrapper, questionData, answerData) {

    const container = document.createElement('div');
    container.style.width = '100%';
    container.style.display = 'grid';
    container.style.alignItems = 'center';
    container.style.marginLeft = '5px';
    container.style.marginTop = '3px';
    wrapper.appendChild(container);

    var updateValue = (value) => {
        answerData.answerText = value.trim();
        findErrorPolicy(questionData, 'edit');
    }

    const text = document.createElement('input');
    text.type = 'text';
    text.style.width = '100%';
    text.value = answerData.answerText;
    text.style.boxSizing = 'border-box';
    text.classList.add("text");
    text.classList.add("editInput");
    text.classList.add("correct");
    text.placeholder = translationse['findErrorCorrectWord'][lang];
    text.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    container.appendChild(text);

    addTextReplacement(questionData, container, text,
        `text-review-answer-correct-${answerData.eTag}`, updateValue);
}


// ----------------------------------------------------------
// Creates the corrected phrase including the correct word
// ----------------------------------------------------------
function appendFindErrorCorrectedPhrase(wrapper, questionData, answerData) {

    const container = document.createElement('div');
    container.style.width = '100%';
    container.style.display = 'grid';
    container.style.alignItems = 'center';
    container.style.boxSizing = 'border-box';
    container.style.marginTop = '3px';
    wrapper.appendChild(container);

    var updateValue = (value) => {
        answerData.phrase = value.trim();
        findErrorPolicy(questionData, 'edit');
    }

    const correctedPhrase = document.createElement('textarea');
    correctedPhrase.type = 'text';
    correctedPhrase.style.width = '100%';
    correctedPhrase.placeholder = translationse['findErrorCorrectedStatement'][lang];
    correctedPhrase.value = answerData.phrase;
    correctedPhrase.rows = '3';
    correctedPhrase.classList.add("text");
    correctedPhrase.classList.add("editTextArea");
    correctedPhrase.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    container.appendChild(correctedPhrase);

    addTextReplacement(questionData, container, correctedPhrase,
        `text-review-answer-phrase-${answerData.eTag}`, updateValue);
}


// ----------------------------------------------------------
// Data policy adding/removing/editing a find-error
// ----------------------------------------------------------
function findErrorPolicy(questionData, action) {

    markEditorModified();

    const schema = schemas.questions.find(obj => obj["kind"] === questionData.questionKind);
    let messages = [];
    let editFailed = false;

    (questionData.answers || []).forEach((answer, answerIndex) => {

        // --------------------------------------------
        // Validations for the "error word"

        if (answer.reference == null) return;
        let refWord = answer.reference.trim();

        if (refWord.length >= schema.answers.reference.minimum) {

            // Check if the value 'answer.reference' exists and only one time inside the text 'questionData.affirmation'
            if (refWord != '' && questionData.affirmation.indexOf(refWord) == -1) {
                addQuestionNotification(answerIndex, translationse['findErrorStatementMissesReferenceWord'][lang], messages);
                editFailed = true;
            }

            // Count the number of times refWord exists in the affirmation text
            let count = 0;
            let position = questionData.affirmation.indexOf(refWord);

            while (position !== -1) {
                count++;
                position = questionData.affirmation.indexOf(refWord, position + refWord.length); // Search for the next occurrence

                if (count > 1) {
                    addQuestionNotification(answerIndex, translationse['findErrorStatementManyTimesReference'][lang], messages);
                    editFailed = true;
                    break;
                }
            }
        }


        // --------------------------------------------
        // Validations for the "corrected word"

        if (answer.answerText == null) return;
        let textWord = answer.answerText.trim();

        if (textWord.length >= schema.answers.answerText.minimum) {

            // Check if the value 'answer.answerText' exists and only one time inside the text 'answer.phrase'
            if (textWord != '' && answer.phrase.indexOf(textWord) == -1) {
                addQuestionNotification(answerIndex, translationse['findErrorAnswerPhraseMissesReferenceWord'][lang], messages);
                editFailed = true;
            }


            // Count the number of times textWord exists in the answer-phrase text
            let count = 0;
            let position = answer.phrase.indexOf(textWord);

            while (position !== -1) {
                count++;
                position = answer.phrase.indexOf(textWord, position + textWord.length); // Search for the next occurrence

                if (count > 1) {
                    addQuestionNotification(answerIndex, translationse['findErrorAnswerPhraseManyTimesReference'][lang], messages);
                    editFailed = true;
                    break;
                }
            }
        }
    });


    return isQuestionPolicyCompliance(questionData, action,
        schema, messages, false, false, editFailed);
}

// ----------------------------------------------------------
// After reviewing the question texts generated by AI, display 
// all the texts to the user. Each text is displayed below its 
// corresponding input.
// ----------------------------------------------------------
function fillTextReviewFindError(reviewedQuestion, questionData) {

    reviewedQuestion.answers.forEach(reviewedAnswer => {

        const answerData = questionData.answers.find(ans => ans.eTag == reviewedAnswer.eTag);

        let phraseId = `text-review-answer-phrase-${reviewedAnswer.eTag}`
        let correctId = `text-review-answer-correct-${reviewedAnswer.eTag}`
        let incorrectId = `text-review-answer-incorrect-${reviewedAnswer.eTag}`

        if (aredif(answerData.phrase, reviewedAnswer.phrase))
            setReviewedText(questionData, phraseId, reviewedAnswer.phrase);

        if (aredif(answerData.answerText, reviewedAnswer.answerText))
            setReviewedText(questionData, correctId, reviewedAnswer.answerText);

        if (aredif(answerData.reference, reviewedAnswer.reference))
            setReviewedText(questionData, incorrectId, reviewedAnswer.reference);
    })
}
