// ----------------------------------------------------------
// Set the schema with customized user language
// ----------------------------------------------------------
function setSchemaQuestionWordbox(schema) {

    schema.phrase.label = translationse['word'][lang];
    schema.answers.range.label = translationse['words'][lang];
    schema.answers.answerText.label = translationse['word'][lang];
    schema.answers.isValid.label = translationse['words'][lang];
}


// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionWordboxEditor(questionData, questionWrapper, questionIndex, kindTitle) {

    markEditorModified();

    kindTitle.innerText = translationse['wordboxTitle1'][lang];

    const headerDiv = document.createElement('div');
    headerDiv.classList.add('editLabel');
    headerDiv.classList.add("text");
    headerDiv.innerText = translationse['wordboxHeader1'][lang];
    questionWrapper.appendChild(headerDiv);

    const helpDiv = document.createElement('div');
    helpDiv.classList.add('helpLabel');
    helpDiv.classList.add("text");
    helpDiv.style.fontSize = '16px';
    helpDiv.innerText = translationse['wordboxHelp1'][lang];
    questionWrapper.appendChild(helpDiv);

    createAddAnswerButton(questionWrapper, '3px',
        () => {
            if (wordboxPolicy(questionData, 'add')) {
                createQuestionWordboxItem(questionWrapper, questionIndex, questionData);
                wordboxPolicy(questionData, 'edit');
            }
        });

    if (questionData.answers != null)
        questionData.answers.forEach((answerData) =>
            createQuestionWordboxItem(questionWrapper, questionIndex, questionData, answerData));


    const phraseText = questionWrapper.querySelector(`[data-id="question-phrase"]`);
    phraseText.placeholder = translationse['wordboxIncompletePhrase'][lang];
    phraseText.addEventListener('input', () => {
        wordboxPolicy(questionData, 'edit');
        markQuestionToReview(questionData);
    });


    // Set the phrase header
    const phraseContainer = questionWrapper.querySelector('[id="question-phrase-text-container"]');

    const phraseHeaderDiv = document.createElement('div');
    phraseHeaderDiv.classList.add('helpLabel');
    phraseHeaderDiv.classList.add("text");
    phraseHeaderDiv.style.fontSize = '16px';
    phraseHeaderDiv.innerText = translationse['wordboxIncompletePhraseHeader'][lang];
    questionWrapper.insertBefore(phraseHeaderDiv, phraseContainer);
}


// ----------------------------------------------------------
// Create an empty or filled item
// ----------------------------------------------------------
function createQuestionWordboxItem(questionWrapper, questionIndex, questionData, answerData = null) {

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
        wordboxPolicy(questionData, 'edit');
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
        wordboxPolicy(questionData, 'edit');
    }

    const textbox = document.createElement('input');
    textbox.type = 'text'
    textbox.value = answerData.answerText;
    textbox.style.boxSizing = 'border-box';
    textbox.classList.add("text");
    textbox.classList.add("editInput");
    textbox.style.paddingTop = '2px';
    textbox.style.paddingLeft = '5px';
    textbox.style.width = '100%';
    textbox.htmlFor = checkbox.id;
    textbox.placeholder = translationse['choice'][lang];
    textbox.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    textContainer.appendChild(textbox);

    addTextReplacement(questionData, textContainer, textbox,
        `text-review-answer-${answerData.eTag}`, updateValue);

    addRemoveWordboxButton(questionData, questionWrapper, answerWrapper, questionData, answerData);

    insertAnswer(questionWrapper, answerWrapper);
}


// ----------------------------------------------------------
// Adds the remove answer button
// ----------------------------------------------------------
function addRemoveWordboxButton(questionWrapper, wrapper, questionData, answerData) {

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
        if (wordboxPolicy(questionData, 'del')) {
            removeAllEventListeners(removeLine);
            deleteAnswer(questionWrapper, [wrapper], questionData, answerData);
            wordboxPolicy(questionData, 'edit');
        }
    });

    container.appendChild(removeLine);
    wrapper.appendChild(container);
}


// ----------------------------------------------------------
// Data policy adding/removing/editing a word item
// ----------------------------------------------------------
function wordboxPolicy(questionData, action) {

    markEditorModified();

    const schema = schemas.questions.find(obj => obj["kind"] === questionData.questionKind);
    let messages = [];
    let editFailed = false;

    // Create a case-insensitive regular expression for the word "[%%]"
    const regex = /\[%\]/g;
    const areValids = questionData.answers.filter(ans => ans.isValid === true).length;


    // Count the number of tags inside the phrase
    let tagCount = 0;
    while ((matches = regex.exec(questionData.phrase)) !== null) { tagCount++; }

    if (tagCount != areValids) {

        addQuestionNotification(null, translationse['wordboxInvalidTagCount'][lang]
            .replace('{isvalid-count}', areValids)
            .replace('{tag-count}', tagCount)
            .replace('{plurial}', areValids > 1 ? 's' : '')
            .replace('{plurial}', areValids > 1 ? 's' : '')
            .replace('{plurial}', areValids > 1 ? 's' : '')
            .replace('{plurial}', areValids > 1 ? 's' : ''), messages);
        editFailed = true;

    } else {

        let sentences = questionData.phrase.split('.');

        let any = sentences.some(sentence => {

            // Count the number of tags inside the sentence
            let tagCount = 0;
            while ((matches = regex.exec(sentence)) !== null) { tagCount++; }

            return tagCount > 1;
        });

        if (any) {
            addQuestionNotification(null, translationse['wordboxOneTagBySentence'][lang], messages);
            editFailed = true;
        }
    }

    return isQuestionPolicyCompliance(questionData, action,
        schema, messages, false, false, editFailed);
}


// ----------------------------------------------------------
// After reviewing the question texts generated by AI, display 
// all the texts to the user. Each text is displayed below its 
// corresponding input.
// ----------------------------------------------------------
function fillTextReviewWordbox(reviewedQuestion, questionData) {

    reviewedQuestion.answers.forEach(reviewedAnswer => {

        const answerData = questionData.answers.find(ans => ans.eTag == reviewedAnswer.eTag);

        if (aredif(answerData.answerText, reviewedAnswer.answerText))
            setReviewedText(questionData, `text-review-answer-${reviewedAnswer.eTag}`, reviewedAnswer.answerText);
    })
}
