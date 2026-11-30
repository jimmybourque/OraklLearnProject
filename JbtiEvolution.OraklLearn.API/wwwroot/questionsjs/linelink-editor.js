// ----------------------------------------------------------
// Set the schema with customized user language
// ----------------------------------------------------------
function setSchemaQuestionLineLink(schema) {

    schema.answers.range.label = translationse['lineLinklinks'][lang];
    schema.answers.answerText.label = translationse['lineLinkLeftWord'][lang];
    schema.answers.reference.label = translationse['lineLinkRightWord'][lang];
    schema.answers.phrase.label = translationse['explanation'][lang];
}


// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionLineLinkEditor(questionData, questionWrapper, questionIndex, kindTitle) {

    kindTitle.innerText = translationse['lineLinkTitle'][lang];

    const headerDiv = document.createElement('div');
    headerDiv.classList.add('editLabel');
    headerDiv.classList.add("text");
    headerDiv.innerText = translationse['lineLinkHeader1'][lang];
    questionWrapper.appendChild(headerDiv);

    const helpDiv = document.createElement('div');
    helpDiv.classList.add('helpLabel');
    helpDiv.classList.add("text");
    helpDiv.style.fontSize = '16px';
    helpDiv.innerText = translationse['lineLinkHelp1'][lang];
    questionWrapper.appendChild(helpDiv);


    createAddAnswerButton(questionWrapper, '1px',
        () => {
            if (lineLinkPolicy(questionData, 'add')) {
                createLineLinkItem(questionWrapper, questionIndex, questionData);
                lineLinkPolicy(questionData, 'edit');
            }
        });

    if (questionData.answers != null)
        questionData.answers.forEach((answerData) =>
            createLineLinkItem(questionWrapper, questionIndex, questionData, answerData));
}


// ----------------------------------------------------------
// Create an empty or filled line-link item
// ----------------------------------------------------------
function createLineLinkItem(questionWrapper, questionIndex, questionData, answerData = null) {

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

    // Lines container
    const linesContainer = document.createElement('div');
    linesContainer.style.marginLeft = '3px';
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

    appendLineLinkLeftTextWord(answerWrapper1, questionData, answerData);

    const splitterDiv = document.createElement('div');
    splitterDiv.style.backgroundColor = 'black';
    splitterDiv.style.marginTop = '11px';
    splitterDiv.style.height = '7px';
    splitterDiv.style.minWidth = '10px';
    splitterDiv.style.maxWidth = '10px';
    splitterDiv.classList.add("text");
    answerWrapper1.appendChild(splitterDiv);

    appendLineLinkRightTextWord(answerWrapper1, questionData, answerData);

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

    appendLineLinkExplanation(answerWrapper2, questionData, answerData);

    appendRemoveLineLinkButton(questionWrapper, answerWrapperContainer, questionData, answerData);
}


// ----------------------------------------------------------
// Creates the left word input
// ----------------------------------------------------------
function appendLineLinkLeftTextWord(wrapper, questionData, answerData) {

    const container = document.createElement('div');
    container.style.width = '100%';
    container.style.display = 'grid';
    container.style.alignItems = 'center';
    container.style.marginTop = '3px';
    wrapper.appendChild(container);

    var updateValue = (value) => {
        answerData.answerText = value.trim();
        lineLinkPolicy(questionData, 'edit');
    }

    const text = document.createElement('input');
    text.type = 'text';
    text.style.width = '100%';
    text.style.boxSizing = 'border-box';
    text.value = answerData.answerText;
    text.classList.add("text");
    text.classList.add("editInput");
    text.placeholder = translationse['lineLinkLeftWord'][lang];
    text.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    container.appendChild(text);

    addTextReplacement(questionData, container, text,
        `text-review-answer-left-${answerData.eTag}`, updateValue);
}


// ----------------------------------------------------------
// Creates the right word input
// ----------------------------------------------------------
function appendLineLinkRightTextWord(wrapper, questionData, answerData) {

    const container = document.createElement('div');
    container.style.width = '100%';
    container.style.display = 'grid';
    container.style.alignItems = 'center';
    container.style.marginTop = '3px';
    wrapper.appendChild(container);

    var updateValue = (value) => {
        answerData.reference = value.trim();
        lineLinkPolicy(questionData, 'edit');
    }

    const text = document.createElement('input');
    text.type = 'text';
    text.style.width = '100%';
    text.style.boxSizing = 'border-box';
    text.value = answerData.reference;
    text.classList.add("text");
    text.classList.add("editInput");
    text.placeholder = translationse['lineLinkLeftWord'][lang];
    text.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    container.appendChild(text);

    addTextReplacement(questionData, container, text,
        `text-review-answer-right-${answerData.eTag}`, updateValue);
}


// ----------------------------------------------------------
// Creates the line-link explanation input
// ----------------------------------------------------------
function appendLineLinkExplanation(wrapper, questionData, answerData) {

    const container = document.createElement('div');
    container.style.width = '100%';
    container.style.display = 'grid';
    container.style.alignItems = 'center';
    container.style.boxSizing = 'border-box';
    container.style.marginTop = '3px';
    wrapper.appendChild(container);

    var updateValue = (value) => {
        answerData.phrase = value.trim();
        lineLinkPolicy(questionData, 'edit');
    }

    const explanation = document.createElement('textarea');
    explanation.type = 'text';
    explanation.style.width = '100%';
    explanation.placeholder = translationse['explanation'][lang];
    explanation.value = answerData.phrase;
    explanation.rows = '3';
    explanation.classList.add("text");
    explanation.classList.add("editTextArea");
    explanation.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    container.appendChild(explanation);

    addTextReplacement(questionData, container, explanation,
        `text-review-answer-explanation-${answerData.eTag}`, updateValue);
}


// ----------------------------------------------------------
// Adds the remove answer button
// ----------------------------------------------------------
function appendRemoveLineLinkButton(questionWrapper, wrapper, questionData, answerData) {

    const container = document.createElement('div');
    container.style.position = 'absolute';
    container.style.right = 0;
    container.style.top = 0;
    container.style.marginTop = '4px';
    container.style.marginRight = '3px';

    const removeLine = document.createElement('img');
    removeLine.src = '../images/icons8/id-4887-size-16-color-000000-e69fedaa.png';
    removeLine.style.cursor = 'pointer';

    // Remove the data object when the user clicks the delete button
    removeLine.addEventListener('click', (e) => {
        if (lineLinkPolicy(questionData, 'del')) {
            removeAllEventListeners(removeLine);
            deleteAnswer(questionWrapper, [wrapper], questionData, answerData);
            lineLinkPolicy(questionData, 'edit');
        }
    });

    container.appendChild(removeLine);
    wrapper.appendChild(container);
}


// ----------------------------------------------------------
// Data policy adding/removing/editing a line-link item
// ----------------------------------------------------------
function lineLinkPolicy(questionData, action) {

    markEditorModified();

    const schema = schemas.questions.find(obj => obj["kind"] === questionData.questionKind);
    let messages = [];
    let editFailed = false;

    if (questionData.answers != null) {
        questionData.answers.forEach((answer, answerIndex) => {

            let left = answer.answerText.toLowerCase().trim();
            let right = answer.reference.toLowerCase().trim();
            const others = questionData.answers.filter(answer2 => answer.eTag !== answer2.eTag);

            let duplicated =
                (left != '' && others.some(item => item.answerText.toLowerCase().trim() == left || item.reference.toLowerCase().trim() == left)) ||
                (right != '' && others.some(item => item.answerText.toLowerCase().trim() == right || item.reference.toLowerCase().trim() == right));


            if (left != '' && right != '' && left == right) {
                addQuestionNotification(answerIndex, translationse['lineLinkWordsMatch'][lang], messages);
                editFailed = true;
            }

            if (duplicated) {
                addQuestionNotification(answerIndex, translationse['lineLinkDuplicated'][lang], messages);
                editFailed = true;
            }
        });
    }

    return isQuestionPolicyCompliance(questionData, action,
        schema, messages, false, false, editFailed);
}


// ----------------------------------------------------------
// After reviewing the question texts generated by AI, display 
// all the texts to the user. Each text is displayed below its 
// corresponding input.
// ----------------------------------------------------------
function fillTextReviewLineLink(reviewedQuestion, questionData) {

    reviewedQuestion.answers.forEach(reviewedAnswer => {

        const answerData = questionData.answers.find(ans => ans.eTag == reviewedAnswer.eTag);

        if (aredif(answerData.phrase, reviewedAnswer.phrase))
            setReviewedText(questionData, `text-review-answer-explanation-${reviewedAnswer.eTag}`, reviewedAnswer.phrase);

        if (aredif(answerData.answerText, reviewedAnswer.answerText))
            setReviewedText(questionData, `text-review-answer-left-${reviewedAnswer.eTag}`, reviewedAnswer.answerText);

        if (aredif(answerData.reference, reviewedAnswer.reference))
            setReviewedText(questionData, `text-review-answer-right-${reviewedAnswer.eTag}`, reviewedAnswer.reference);
    })
}
