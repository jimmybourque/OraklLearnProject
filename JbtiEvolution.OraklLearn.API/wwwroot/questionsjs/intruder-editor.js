// ----------------------------------------------------------
// Set the schema with customized user language
// ----------------------------------------------------------
function setSchemaQuestionIntruder(schema) {

    schema.answers.range.label = translationse['suspects'][lang];
    schema.answers.answerText.label = translationse['suspect'][lang];
    schema.answers.isValid.label = translationse['suspect'][lang];
}


// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionIntruderEditor(questionData, questionWrapper, questionIndex, kindTitle) {

    kindTitle.innerText = translationse['intruderTitle'][lang];

    const headerDiv = document.createElement('div');
    headerDiv.classList.add('editLabel');
    headerDiv.classList.add("text");
    headerDiv.innerText = translationse['intruderHeader'][lang];
    questionWrapper.appendChild(headerDiv);

    const helpDiv = document.createElement('div');
    helpDiv.classList.add('helpLabel');
    helpDiv.classList.add("text");
    helpDiv.style.fontSize = '16px';
    helpDiv.innerText = translationse['intruderHelp'][lang];
    questionWrapper.appendChild(helpDiv);

    if (questionData.questionKind != 'yesno') {
        createAddAnswerButton(questionWrapper, '3px',
            () => {
                if (intruderPolicy(questionData, 'add')) {
                    createQuestionIntruderItem(questionWrapper, questionIndex, questionData);
                    intruderPolicy(questionData, 'edit');
                }
            });
    }

    (questionData.answers || []).forEach((answerData) =>
        createQuestionIntruderItem(questionWrapper, questionIndex, questionData, answerData));
}


// ----------------------------------------------------------
// Create an empty or filled item
// ----------------------------------------------------------
function createQuestionIntruderItem(questionWrapper, questionIndex, questionData, answerData = null) {

    // Creates a new object on adding action
    if (answerData == null) {
        answerData = {
            answerText: '',
            isValid: false,
            eTag: generateTimeETag()
        };

        if (!questionData.answers) {
            questionData.answers = [];
        }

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
        intruderPolicy(questionData, 'edit');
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
        intruderPolicy(questionData, 'edit');
    }

    const textbox = document.createElement('input');
    textbox.type = 'text'
    textbox.value = answerData.answerText;
    textbox.classList.add("text");
    textbox.classList.add("editInput");
    textbox.style.paddingTop = '2px';
    textbox.style.paddingLeft = '5px';
    textbox.htmlFor = radio.id;
    textbox.placeholder = translationse['suspect'][lang];
    textbox.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    textContainer.appendChild(textbox);

    addTextReplacement(questionData, textContainer, textbox,
        `text-review-answer-${answerData.eTag}`, updateValue);

    addRemoveIntruderButton(questionWrapper, answerWrapper, questionData, answerData);

    insertAnswer(questionWrapper, answerWrapper);
}


// ----------------------------------------------------------
// Adds the remove answer button
// ----------------------------------------------------------
function addRemoveIntruderButton(questionWrapper, wrapper, questionData, answerData) {

    const container = document.createElement('div');
    container.style.position = 'absolute';
    container.style.right = 0;
    container.style.top = 0;
    container.style.marginTop = '3px';

    const removeLine = document.createElement('img');
    removeLine.src = '../images/icons8/id-4887-size-18-color-000000-bb9a3e90.png';
    removeLine.style.marginLeft = '2px';
    removeLine.style.cursor = 'pointer';

    // Remove the data object when the user clicks the delete button
    removeLine.addEventListener('click', (e) => {
        if (intruderPolicy(questionData, 'del')) {
            removeAllEventListeners(removeLine);
            deleteAnswer(questionWrapper, [wrapper], questionData, answerData);
            intruderPolicy(questionData, 'edit');
        }
    });

    container.appendChild(removeLine);
    wrapper.appendChild(container);
}


// ----------------------------------------------------------
// Data policy adding/removing/editing an item
// ----------------------------------------------------------
function intruderPolicy(questionData, action) {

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
function fillTextReviewIntruder(reviewedQuestion, questionData) {

    reviewedQuestion.answers.forEach(reviewedAnswer => {

        const answerData = questionData.answers.find(ans => ans.eTag == reviewedAnswer.eTag);

        if (aredif(answerData.answerText, reviewedAnswer.answerText))
            setReviewedText(questionData, `text-review-answer-${reviewedAnswer.eTag}`, reviewedAnswer.answerText);
    })
}
