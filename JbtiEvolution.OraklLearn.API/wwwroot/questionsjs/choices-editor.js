// ----------------------------------------------------------
// Set the schema with customized user language
// ----------------------------------------------------------
function setSchemaQuestionChoices(schema) {

    schema.answers.range.label = translationse['choices'][lang];
    schema.answers.answerText.label = translationse['choice'][lang];
    schema.answers.isValid.label = translationse['choices'][lang];
}


// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionChoicesEditor(questionData, questionWrapper, questionIndex, kindTitle) {

    kindTitle.innerText = translationse['choicesTitle'][lang];

    const headerDiv = document.createElement('div');
    headerDiv.classList.add('editLabel');
    headerDiv.classList.add("text");
    headerDiv.innerText = translationse['choicesHeader'][lang];
    questionWrapper.appendChild(headerDiv);

    const helpDiv = document.createElement('div');
    helpDiv.classList.add('helpLabel');
    helpDiv.classList.add("text");
    helpDiv.style.fontSize = '16px';
    helpDiv.innerText = translationse['choicesHelp'][lang];
    questionWrapper.appendChild(helpDiv);

    createAddAnswerButton(questionWrapper, '3px',
        () => {
            if (choicesPolicy(questionData, 'add')) {
                createQuestionChoicesItem(questionWrapper, questionIndex, questionData);
                choicesPolicy(questionData, 'edit');
            }
        });

    if (questionData.answers != null)
        questionData.answers.forEach((answerData) =>
            createQuestionChoicesItem(questionWrapper, questionIndex, questionData, answerData));
}


// ----------------------------------------------------------
// Create an empty or filled item
// ----------------------------------------------------------
function createQuestionChoicesItem(questionWrapper, questionIndex, questionData, answerData = null) {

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

    const checkbox = document.createElement('input');
    checkbox.classList.add("answer");
    checkbox.classList.add("input-isvalid-checkbox");
    checkbox.classList.add("user-input");
    checkbox.classList.add("text");
    checkbox.style.position = 'absolute';
    checkbox.style.left = 0;
    checkbox.style.top = 0;
    checkbox.type = 'checkbox';
    checkbox.name = `question-${questionIndex}`;
    checkbox.checked = answerData.isValid;
    checkbox.addEventListener('input', (e) => {
        answerData.isValid = checkbox.checked;
        choicesPolicy(questionData, 'edit');
        markQuestionToReview(questionData);
    });
    answerWrapper.appendChild(checkbox);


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
        choicesPolicy(questionData, 'edit');
    }

    const textbox = document.createElement('input');
    textbox.type = 'text'
    textbox.value = answerData.answerText;
    textbox.style.boxSizing = 'border-box';
    textbox.classList.add("text");
    textbox.classList.add("editInput");
    textbox.style.paddingTop = '2px';
    textbox.style.paddingLeft = '5px';
    textbox.htmlFor = checkbox.id;
    textbox.placeholder = translationse['choice'][lang];
    textbox.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    textContainer.appendChild(textbox);

    addTextReplacement(questionData, textContainer, textbox,
        `text-review-answer-${answerData.eTag}`, updateValue);

    addRemoveChoicesButton(questionWrapper, answerWrapper, questionData, answerData);

    insertAnswer(questionWrapper, answerWrapper);
}


// ----------------------------------------------------------
// Adds the remove answer button
// ----------------------------------------------------------
function addRemoveChoicesButton(questionWrapper, wrapper, questionData, answerData) {

    const container = document.createElement('div');
    container.style.position = 'absolute';
    container.style.right = 0;
    container.style.top = 0;
    container.style.marginTop = '3px';

    const removeLine = document.createElement('img');
    removeLine.src = '../images/icons8/id-4887-size-18-color-000000-bb9a3e90.png';
    removeLine.style.marginLeft = '4px';
    removeLine.style.cursor = 'pointer';

    // Remove the data object when the user clicks the delete button
    removeLine.addEventListener('click', (e) => {
        if (choicesPolicy(questionData, 'del')) {
            removeAllEventListeners(removeLine);
            deleteAnswer(questionWrapper, [wrapper], questionData, answerData);
            choicesPolicy(questionData, 'edit');
        }
    });

    container.appendChild(removeLine);
    wrapper.appendChild(container);
}


// ----------------------------------------------------------
// Data policy adding/removing/editing a selection item
// ----------------------------------------------------------
function choicesPolicy(questionData, action) {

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
function fillTextReviewChoices(reviewedQuestion, questionData) {

    reviewedQuestion.answers.forEach(reviewedAnswer => {

        const answerData = questionData.answers.find(ans => ans.eTag == reviewedAnswer.eTag);

        if (aredif(answerData.answerText, reviewedAnswer.answerText))
            setReviewedText(questionData, `text-review-answer-${reviewedAnswer.eTag}`, reviewedAnswer.answerText);
    })
}
