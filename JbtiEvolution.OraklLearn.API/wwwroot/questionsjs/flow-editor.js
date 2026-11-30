// ----------------------------------------------------------
// Set the schema with customized user language
// ----------------------------------------------------------
function setSchemaQuestionFlow(schema) {

    schema.answers.range.label = translationse['steps'][lang];
    schema.answers.answerText.label = translationse['step'][lang];
}


// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionFlowEditor(questionData, questionWrapper, questionIndex, kindTitle) {

    kindTitle.innerText = translationse['flowTitle'][lang];

    const headerDiv = document.createElement('div');
    headerDiv.classList.add('editLabel');
    headerDiv.classList.add("text");
    headerDiv.innerText = translationse['flowHeader'][lang];
    questionWrapper.appendChild(headerDiv);

    const helpDiv = document.createElement('div');
    helpDiv.classList.add('helpLabel');
    helpDiv.classList.add("text");
    helpDiv.style.fontSize = '16px';
    helpDiv.innerText = translationse['flowHelp'][lang];
    questionWrapper.appendChild(helpDiv);

    createAddAnswerButton(questionWrapper, '0px',
        () => {
            if (flowPolicy(questionData, 'add')) {
                createQuestionFlowItem(questionWrapper, questionIndex, questionData);
                flowPolicy(questionData, 'edit');
            }
        });

    if (questionData.answers != null)
        questionData.answers.forEach((answerData) =>
            createQuestionFlowItem(questionWrapper, questionIndex, questionData, answerData));
}


// ----------------------------------------------------------
// Create an empty or filled item
// ----------------------------------------------------------
function createQuestionFlowItem(questionWrapper, questionIndex, questionData, answerData = null) {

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

    const textContainer = document.createElement('div');
    textContainer.style.width = '100%';
    textContainer.style.paddingTop = '2px';
    textContainer.style.display = 'grid';
    textContainer.style.alignItems = 'center';
    textContainer.style.marginRight = '22px';
    answerWrapper.appendChild(textContainer);

    var updateValue = (value) => {
        answerData.answerText = value.trim();
        flowPolicy(questionData, 'edit');
    }

    const textbox = document.createElement('input');
    textbox.type = 'text'
    textbox.value = answerData.answerText;
    textbox.classList.add("text");
    textbox.classList.add("editInput");
    textbox.placeholder = translationse['step'][lang];
    textbox.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    textContainer.appendChild(textbox);

    addTextReplacement(questionData, textContainer, textbox,
        `text-review-answer-${answerData.eTag}`, updateValue);

    addRemoveFlowButton(questionWrapper, answerWrapper, questionData, answerData);

    insertAnswer(questionWrapper, answerWrapper);
}


// ----------------------------------------------------------
// Adds the remove answer button
// ----------------------------------------------------------
function addRemoveFlowButton(questionWrapper, wrapper, questionData, answerData) {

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
        if (flowPolicy(questionData, 'del')) {
            deleteAnswer(questionWrapper, [wrapper], questionData, answerData);
            flowPolicy(questionData, 'edit');
        }
    });

    container.appendChild(removeLine);
    wrapper.appendChild(container);
}


// ----------------------------------------------------------
// Data policy adding/removing/editing a step item
// ----------------------------------------------------------
function flowPolicy(questionData, action) {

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
function fillTextReviewFlow(reviewedQuestion, questionData) {

    reviewedQuestion.answers.forEach(reviewedAnswer => {

        const answerData = questionData.answers.find(ans => ans.eTag == reviewedAnswer.eTag);
        
        if (aredif(answerData.answerText, reviewedAnswer.answerText))
            setReviewedText(questionData, `text-review-answer-${reviewedAnswer.eTag}`, reviewedAnswer.answerText);
    })
}
