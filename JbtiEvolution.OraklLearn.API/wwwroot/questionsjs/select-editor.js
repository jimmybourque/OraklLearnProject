// ----------------------------------------------------------
// Set the schema with customized user language
// ----------------------------------------------------------
function setSchemaQuestionSelect(schema) {

    schema.answers.range.label = translationse['choices'][lang];
    schema.answers.answerText.label = translationse['choice'][lang];
    schema.answers.isValid.label = translationse['choice'][lang];
}


// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionSelectEditor(questionData, questionWrapper, questionIndex, kindTitle) {

    if (questionData.questionKind == 'yesno')
        kindTitle.innerText = translationse['yesnoTitle'][lang];
    else
        kindTitle.innerText = translationse['selectTitle'][lang];

    const headerDiv = document.createElement('div');
    headerDiv.classList.add('editLabel');
    headerDiv.classList.add("text");
    headerDiv.innerText = translationse['selectHeader'][lang];
    questionWrapper.appendChild(headerDiv);

    const helpDiv = document.createElement('div');
    helpDiv.classList.add('helpLabel');
    helpDiv.classList.add("text");
    helpDiv.style.fontSize = '16px';
    helpDiv.innerText = translationse['selectHelp'][lang];
    questionWrapper.appendChild(helpDiv);

    if (questionData.questionKind != 'yesno') {
        createAddAnswerButton(questionWrapper, '3px',
            () => {
                if (selectPolicy(questionData, 'add')) {
                    createQuestionSelectItem(questionWrapper, questionIndex, questionData);
                    selectPolicy(questionData, 'edit');
                }
            });
    }

    if (questionData.answers != null)
        questionData.answers.forEach((answerData) =>
            createQuestionSelectItem(questionWrapper, questionIndex, questionData, answerData));
}


// ----------------------------------------------------------
// Create an empty or filled item
// ----------------------------------------------------------
function createQuestionSelectItem(questionWrapper, questionIndex, questionData, answerData = null) {

    // Creates a new object on adding action
    if (answerData == null) {
        answerData = {
            answerText: '',
            isValid: false,
            eTag: generateTimeETag()
        };

        questionData.answers.push(answerData);
    } else {
        if (!answerData.eTag)
            answerData.eTag = generateTimeETag();
    }


    const answerWrapper = document.createElement('div');
    answerWrapper.classList.add('editionAnswerWrapper');
    answerWrapper.style.position = 'relative';

    const radio = document.createElement('input');
    radio.classList.add("answer");
    radio.classList.add("input-isvalid-radio");
    radio.classList.add("user-input");
    radio.classList.add("text");
    radio.style.position = 'absolute';
    radio.style.left = 0;
    radio.style.top = 0;
    radio.type = 'radio';
    radio.name = `question-${questionIndex}`;
    radio.checked = answerData.isValid;
    radio.addEventListener('change', (e) => {
        questionData.answers.forEach((a) => { a.isValid = false; });
        answerData.isValid = radio.checked;
        selectPolicy(questionData, 'edit');
    });
    answerWrapper.appendChild(radio);


    const textContainer = document.createElement('div');
    textContainer.style.width = '100%';
    textContainer.style.paddingTop = '2px';
    textContainer.style.paddingLeft = '30px';
    textContainer.style.paddingRight = '22px';
    textContainer.style.display = 'grid';
    textContainer.style.alignItems = 'center';
    answerWrapper.appendChild(textContainer);

    var updateValue = (value) => {
        answerData.answerText = value.trim();
        selectPolicy(questionData, 'edit');
    }

    // Editable input
    const textbox = document.createElement('input');
    textbox.type = 'text'
    textbox.value = answerData.answerText;
    textbox.style.boxSizing = 'border-box';
    textbox.classList.add("text");
    textbox.classList.add("editInput");
    textbox.style.width = '100%';
    textbox.htmlFor = radio.id;
    textbox.placeholder = translationse['choice'][lang];
    textbox.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    textContainer.appendChild(textbox);

    addTextReplacement(questionData, textContainer, textbox,
        `text-review-answer-${answerData.eTag}`, updateValue);

    addRemoveSelectButton(questionWrapper, answerWrapper, questionData, answerData);

    insertAnswer(questionWrapper, answerWrapper);
}


// ----------------------------------------------------------
// Adds the remove answer button
// ----------------------------------------------------------
function addRemoveSelectButton(questionWrapper, wrapper, questionData, answerData) {

    if (questionData.questionKind != 'yesno') {

        const container = document.createElement('div');
        container.style.position = 'absolute';
        container.style.right = 0;
        container.style.top = 0;
        container.style.marginTop = '3px';

        const removeLine = document.createElement('img');
        removeLine.src = '../images/icons8/id-4887-size-18-color-000000-bb9a3e90.png';
        removeLine.style.cursor = 'pointer';

        // Remove the data object when the user clicks the delete button
        removeLine.addEventListener('click', (e) => {
            if (selectPolicy(questionData, 'del')) {
                removeAllEventListeners(removeLine);
                deleteAnswer(questionWrapper, [wrapper], questionData, answerData);
                selectPolicy(questionData, 'edit');
            }
        });

        container.appendChild(removeLine);
        wrapper.appendChild(container);
    }
}


// ----------------------------------------------------------
// Data policy adding/removing/editing a selection item
// ----------------------------------------------------------
function selectPolicy(questionData, action) {

    markEditorModified();

    const schema = schemas.questions.find(obj => obj["kind"] === questionData.questionKind);
    let messages = [];

    return isQuestionPolicyCompliance(questionData, action, schema, messages);
}


// ----------------------------------------------------------
// After reviewing the question texts generated by AI, display 
// all the texts to the user. Each text is displayed below its 
// corresponding input.
// ----------------------------------------------------------
function fillTextReviewSelect(reviewedQuestion, questionData) {

    reviewedQuestion.answers.forEach(reviewedAnswer => {

        const answerData = questionData.answers.find(ans => ans.eTag == reviewedAnswer.eTag);

        if ( aredif(answerData.answerText, reviewedAnswer.answerText))
            setReviewedText(questionData, `text-review-answer-${reviewedAnswer.eTag}`, reviewedAnswer.answerText);
    })
}
