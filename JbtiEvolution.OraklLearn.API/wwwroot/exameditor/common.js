// ----------------------------------------------------------
// Generate an eTag from the date time.
// ----------------------------------------------------------
var etagInternalUniqueKey = 0;
function generateTimeETag() {

    etagInternalUniqueKey++;

    const ticksPerMillisecond = 10000; // 1 tick = 100 nanoseconds
    const epochTicks = 621355968000000000; // Ticks from 0001-01-01 to 1970-01-01
    const now = new Date();
    const ticks = epochTicks + (now.getTime() * ticksPerMillisecond);
    return ticks.toString() + etagInternalUniqueKey.toString();
}


// ----------------------------------------------------------
// Assign fresh client identities when a question is duplicated.
// Existing questions must keep their identities across editor renders,
// but a duplicated question and its children must never share them.
// ----------------------------------------------------------
function resetQuestionETagsForDuplication(questionData) {
    questionData.eTag = generateTimeETag();

    questionData.answers?.forEach(answerData => {
        answerData.eTag = generateTimeETag();
    });

    questionData.referencesETag?.forEach(referenceData => {
        referenceData.eTag = generateTimeETag();
    });

    return questionData;
}


// ----------------------------------------------------------
// Remove the response item from the list of the parent element.
// ----------------------------------------------------------
function deleteAnswer(questionWrapper, answerWrappers, questionData, answerData) {

    answerWrappers.forEach((answerWrapper, i) => {
        questionWrapper.removeChild(answerWrapper);
    });

    const index = questionData.answers.findIndex(answer => answer.eTag === answerData.eTag);
    questionData.answers.splice(index, 1);
}


// ----------------------------------------------------------
// Insert the item before the 'Add' button in the parent element.
// ----------------------------------------------------------
function insertAnswer(questionWrapper, answerWrapper) {

    const addBtn = questionWrapper.querySelectorAll('#add-button');

    if (addBtn)
        questionWrapper.insertBefore(answerWrapper, addBtn[0]);
    else
        console.error('add button not found');
}


// ----------------------------------------------------------
// Add an 'Add' button to the parent element.
// ----------------------------------------------------------
function createAddAnswerButton(parentElement, leftMargin, delegate) {

    // Add an "Add" button.
    const answerWrapper = document.createElement('div');
    answerWrapper.id = 'add-button';
    answerWrapper.classList.add('editionAnswerWrapper');
    answerWrapper.style.marginLeft = leftMargin;

    const addImg = document.createElement('img');
    addImg.src = '../images/icons8/id-60950-size-22-color-000000-136d774c.png';
    addImg.style.marginTop = '4px';
    addImg.style.cursor = 'pointer';
    addImg.addEventListener('click', () => delegate());
    answerWrapper.appendChild(addImg);

    parentElement.appendChild(answerWrapper);

    return answerWrapper;
}


// ----------------------------------------------------------
// Display notification messages associated with a specific question
// ----------------------------------------------------------
function displayQuestionNotifications(questionData, messages) {

    const container = questionData.notificationsDiv;
    container.classList.add('text');
    container.style.paddingTop = '10px';
    container.style.paddingLeft = '10px';
    container.style.paddingRight = '10px';

    while (container.firstChild) {
        container.removeChild(container.firstChild);
    }


    if (messages.length == 0) {

        const messageDiv = document.createElement('div');
        messageDiv.style.marginBottom = '2px';

        // Severity
        const severityDiv = document.createElement('span');
        severityDiv.classList.add('notificationSeverity');
        severityDiv.style.backgroundColor = 'green';
        severityDiv.innerText = 'ok';
        messageDiv.appendChild(severityDiv);

        // Message
        const messageSpan = document.createElement('span');
        messageSpan.classList.add('notificationMessage');
        messageSpan.innerText = translationse['questionWellConfigured'][lang];
        messageDiv.appendChild(messageSpan);

        container.appendChild(messageDiv);
        return;
    }

    if (questionData.muted) {
        messages = messages.filter(message => message.severity != 'remark');
    }

    sortQuestionNotifications(messages).forEach((message) => {

        const messageDiv = document.createElement('div');
        messageDiv.style.paddingBottom = '5px';

        let tagBg = message.severity == 'error' ? '#800'
            : (message.severity == 'warning' ? '#D87700' : '#999');

        // Severity
        const severityDiv = document.createElement('span');
        severityDiv.style.backgroundColor = tagBg;
        severityDiv.classList.add('notificationSeverity');
        messageDiv.appendChild(severityDiv);

        if (message.severity == 'error')
            severityDiv.innerText = translationse['error'][lang];
        else if (message.severity == 'warning')
            severityDiv.innerText = translationse['oups'][lang];
        else
            severityDiv.innerText = translationse['remark'][lang];

        // Answer index
        let line = message.index != null ? translationse['line'][lang] + ` ${message.index + 1}: ` : '';

        // Message
        const messageSpan = document.createElement('span');
        messageSpan.classList.add('notificationMessage');
        messageSpan.innerText = line + message.message;
        messageDiv.appendChild(messageSpan);

        container.appendChild(messageDiv);
    });
}


// ----------------------------------------------------------
// Sort notifications by severity, followed by index. 
// Notifications with a null index are placed at the end. 
// Any ad-hoc notifications, such as "trying to add or 
// remove an event"", are placed at the beginning.
// ----------------------------------------------------------
function sortQuestionNotifications(arr) {

    return arr.sort((a, b) => {
        // Define the order of severity
        const severityOrder = { warning: 1, error: 2 };
        const severityA = severityOrder[a.severity] || 3; // Default to 3 for unknown severity
        const severityB = severityOrder[b.severity] || 3;

        // Compare severity
        if (severityA !== severityB) {
            return severityA - severityB; // Lower severity value comes first
        }

        // Compare index within the same severity
        if (a.index === null && b.index === null) {
            return 0; // Both are null, maintain their order
        } else if (a.index === null) {
            return 1; // a goes after b
        } else if (b.index === null) {
            return -1; // b goes after a
        } else {
            return a.index - b.index; // Both are numbers, sort in ascending order
        }
    });

    return arr;
}


// ----------------------------------------------------------
// Add an error message to the list
// ----------------------------------------------------------
function addQuestionNotification(answerIndex, message, messages, severity = 'error') {

    messages.push({ index: answerIndex, message, severity });
}


// ----------------------------------------------------------
// Apply the question policy and update the question status
// ----------------------------------------------------------
function isQuestionPolicyCompliance(questionData, action, schema, messages,
    addFailed = false, delFailed = false, editFailed = false) {

    let result = _isQuestionPolicyCompliance(questionData, action,
        schema, messages, addFailed, delFailed, editFailed);

    questionData.questionIndexDiv.class = '';

    if (action !== 'add' && action !== 'del') {

        // Updates the question index status
        questionData.questionIndexDiv.classList = [];
        questionData.questionIndexParent.style.cursor = 'pointer';
        questionData.questionIndexDiv.style.opacity = null;
        questionData.questionIndexParent.style.opacity = null;

        if (questionData.displayed == false) {
            questionData.questionIndexDiv.style.opacity = '0.5';
            questionData.questionIndexParent.style.cursor = 'not-allowed';
            questionData.questionIndexParent.style.opacity = '0.2';
        }

        if (questionData.policyHasError && questionData.policyHasRemark)
            questionData.questionIndexDiv.classList.add('notification-error-remark');
        else if (questionData.policyHasError)
            questionData.questionIndexDiv.classList.add('notification-error');
        else if (result == 'remark' && questionData.muted != true)
            questionData.questionIndexDiv.classList.add('notification-remark');
        else
            questionData.questionIndexDiv.classList.add('notification-success');
    }

    updateStateBarAlerts();

    return result != 'error';
}


// ----------------------------------------------------------
// Apply the question policy and update the question status
// ----------------------------------------------------------
function updateQuestionPolicyCompliance(questionData,
    addFailed = false, delFailed = false, editFailed = false) {

    if (questionData.questionKind === 'choices')
        choicesPolicy(questionData, 'scan', addFailed, delFailed, editFailed);
    else if (questionData.questionKind === 'yesno' || questionData.questionKind === 'select')
        selectPolicy(questionData, 'scan', addFailed, delFailed, editFailed);
    else if (questionData.questionKind === 'text')
        textboxPolicy(questionData, 'scan', addFailed, delFailed, editFailed);
    else if (questionData.questionKind === 'wordbox')
        wordboxPolicy(questionData, 'scan', addFailed, delFailed, editFailed);
    else if (questionData.questionKind === 'finderror')
        findErrorPolicy(questionData, 'scan', addFailed, delFailed, editFailed);
    else if (questionData.questionKind === 'linelink')
        lineLinkPolicy(questionData, 'scan', addFailed, delFailed, editFailed);
    else if (questionData.questionKind === 'matrixcategory')
        matrixCategoryPolicy(questionData, 'scan', addFailed, delFailed, editFailed);
    else if (questionData.questionKind === 'flow')
        flowPolicy(questionData, 'scan', addFailed, delFailed, editFailed);
    else if (questionData.questionKind === 'scrambled')
        scrambledPolicy(questionData, 'scan', addFailed, delFailed, editFailed);
    else if (questionData.questionKind === 'intruder')
        intruderPolicy(questionData, 'scan', addFailed, delFailed, editFailed);
    else
        console.error('updateQuestionPolicyCompliance::unknown question kind');
}


// ----------------------------------------------------------
// Generic data policy for a question
// ----------------------------------------------------------
function _isQuestionPolicyCompliance(questionData, action, schema, messages,
    addFailed = false, delFailed = false, editFailed = false) {

    // ----------------------------------------------------------
    // Be sure that the number of answers is within the range 
    // when adding or removing.
    // ----------------------------------------------------------
    if (schema.answers != null) {

        if (questionData.answers == null) {
            addQuestionNotification(null, translationse["answersMissingArray"][lang], messages);
            return 'error';
        }

        const answerCount = questionData.answers.flat().length;

        if (action == 'add' && answerCount == schema.answers.range.maximum) {
            addQuestionNotification(null, translationse['arrayCountMax'][lang]
                .replace('{label}', schema.answers.range.label.toLowerCase())
                .replace('{maximum}', schema.answers.range.maximum),
                messages, 'warning');
            addFailed = true;
        }

        if (action == 'del' && answerCount == schema.answers.range.minimum) {
            addQuestionNotification(null, translationse['arrayCountMin'][lang]
                .replace('{label}', schema.answers.range.label.toLowerCase())
                .replace('{minimum}', schema.answers.range.minimum),
                messages, 'warning');
            delFailed = true;
        }
    }


    if (schema.answers?.answerText && questionData.answers.some(answer => answer.answerText != null)) {

        questionData.answers.forEach((answer, answerIndex) => {

            // Check if the answer is duplicated
            let left = answer.answerText.toLowerCase().trim();
            const others = questionData.answers.filter(answer2 => answer.eTag !== answer2.eTag);

            let duplicated = (left != '' &&
                others.some(item => item.answerText.toLowerCase().trim() == left));

            if (duplicated) {
                addQuestionNotification(answerIndex, translationse['duplicatedValue'][lang]
                    .replace('{label}', schema.answers.answerText.label.toLowerCase()),
                    messages);
                editFailed = true;
            }
        });
    }


    // ----------------------------------------------------------
    // Validate the length of a text value
    // ----------------------------------------------------------
    function validateTextLength(value, answerIndex, policy) {

        if (policy.minimum > 0 && (value == null || value.length == 0)) {

            addQuestionNotification(answerIndex, translationse['textLengthEmpty'][lang]
                .replace('{label}', policy.label.toLowerCase()), messages);

            editFailed = true;
            return;
        }
        else if (value.length < policy.minimum || value.length > policy.maximum) {

            addQuestionNotification(answerIndex, translationse['textLength'][lang]
                .replace('{label}', policy.label.toLowerCase())
                .replace('{minimum}', policy.minimum)
                .replace('{maximum}', policy.maximum), messages);
            editFailed = true;

        } else if (policy.minimumWarning && value.length < policy.minimumWarning) {

            addQuestionNotification(answerIndex, translationse['textLengthTooShortWarning'][lang]
                .replace('{label}', policy.label.toLowerCase()), messages, 'remark');

        } else if (policy.maximumWarning && value.length > policy.maximumWarning) {

            addQuestionNotification(answerIndex, translationse['textLengthTooLongWarning'][lang]
                .replace('{label}', policy.label.toLowerCase()), messages, 'remark');
        }
    }


    // ----------------------------------------------------------
    // Validate the number of valid and invalid answers
    // ----------------------------------------------------------
    function validateIsValid(answers, policy) {

        const areValids = answers.filter(ans => ans.isValid === true).length;
        const areInvalids = answers.filter(ans => ans.isValid === false).length;

        if (policy.valid != null) {

            if (areValids < policy.valid.minimum || areValids > policy.valid.maximum) {
                addQuestionNotification(null, translationse['validAnswersRange'][lang]
                    .replace('{label}', policy.label.toLowerCase())
                    .replace('{minimum}', policy.valid.minimum)
                    .replace('{maximum}', policy.valid.maximum), messages);
                editFailed = true;
            }
        }

        if (policy.invalid != null) {

            if (areInvalids < policy.invalid.minimum || areInvalids > policy.invalid.maximum) {
                addQuestionNotification(null, translationse['invalidAnswersRange'][lang]
                    .replace('{label}', policy.label.toLowerCase())
                    .replace('{minimum}', policy.invalid.minimum)
                    .replace('{maximum}', policy.invalid.maximum), messages);
                editFailed = true;
            }
        }
    }


    // ----------------------------------------------------------
    // Validate the number of items in an array
    // ----------------------------------------------------------
    function validateArray(array, answerIndex, policy) {

        if (policy.minimum > 0 && (array == null || array.length == 0)) {

            addQuestionNotification(answerIndex, translationse['arrayCountEmpty'][lang]
                .replace('{label}', policy.label.toLowerCase()), messages);
            return false;
        }

        if (array.length < policy.minimum || array.length > policy.maximum) {
            addQuestionNotification(answerIndex, translationse['arrayCount'][lang]
                .replace('{label}', policy.label.toLowerCase())
                .replace('{minimum}', policy.minimum)
                .replace('{maximum}', policy.maximum), messages);
            return false;
        }
    };


    function hasDuplicates(arr) {

        let seen = new Set();

        for (let num of arr) {

            if (seen.has(num)) {
                return true; // Duplicate found
            }
            seen.add(num);
        }
        return false; // No duplicates
    }


    // Confirm the policy compliance of each properties
    if (schema.questionText != null)
        validateTextLength(questionData.questionText, null, schema.questionText);

    if (schema.explanation != null)
        validateTextLength(questionData.explanation, null, schema.explanation);

    if (schema.correction != null)
        validateTextLength(questionData.correction, null, schema.correction);

    if (schema.answers != null && schema.answers.range != null)
        validateArray(questionData.answers, null, schema.answers.range);

    if (schema.answers != null && schema.answers.isValid != null)
        validateIsValid(questionData.answers, schema.answers.isValid);

    if (schema.affirmation != null)
        validateTextLength(questionData.affirmation, null, schema.affirmation);

    if (schema.phrase != null)
        validateTextLength(questionData.phrase, null, schema.phrase);

    if (schema.references != null) {

        if (hasDuplicates(questionData.references)) {
            addQuestionNotification(null, translationse['duplicatedReferenceValues'][lang]
                .replace('{label}', schema.references.range.label.toLowerCase()), messages);
        }

        if (schema.references.range != null)
            validateArray(questionData.references, null, schema.references.range);

        questionData.references.forEach((reference, referenceIndex) => {
            validateTextLength(reference, referenceIndex, schema.references.text);
        });
    }


    // For each answer, confirm the policy compliance of each answer properties
    if (schema.answers != null) {

        if (questionData.answers == null) {
            // Has been reported above
            return 'error';
        }

        questionData.answers.forEach((answer, answerIndex) => {

            if (schema.answers.answerText != null)
                validateTextLength(answer.answerText, answerIndex, schema.answers.answerText);

            if (schema.answers.reference != null)
                validateTextLength(answer.reference, answerIndex, schema.answers.reference);

            if (schema.answers.phrase != null)
                validateTextLength(answer.phrase, answerIndex, schema.answers.phrase);

            if (schema.answers.references != null) {

                validateArray(answer.references, answerIndex, schema.answers.references.range);

                answer.references.forEach((reference, i) => {
                    validateTextLength(reference, answerIndex, schema.answers.references.text);
                });
            }
        });
    }

    if (questionData.toReview == true)
        addQuestionNotification(null, translationse['shouldReviewByAI'][lang], messages, 'remark');


    questionData.policyHasError = messages.some(message => message.severity == 'error');
    questionData.policyHasRemark = messages.some(message => message.severity == 'remark');

    if (questionData.policyHasError)
        questionData.questionWrapper.style.boxShadow = '3px 3px 3px #a00';
    else if (messages.some(message => message.severity === 'remark'))
        questionData.questionWrapper.style.boxShadow = '3px 3px 3px #666666';
    else
        questionData.questionWrapper.style.boxShadow = '3px 3px 3px darkgreen';


    displayQuestionNotifications(questionData, messages);

    if ((action === 'scan' && questionData.policyHasError) ||
        (action === 'add' && addFailed) ||
        (action === 'del' && delFailed) ||
        (action === 'edit' && editFailed)) {

        questionData.policyCompliance = false;
        reportExamCompliance();

        // Abort the action
        return 'error';
    }

    questionData.policyCompliance = true;

    reportExamCompliance();

    if (questionData.policyHasRemark)
        return 'remark';
    else
        return 'success'; // Will confirm the action
}


// ----------------------------------------------------------
// Removes all event listeners from an input element by
// replacing it with a clone.
// ----------------------------------------------------------
function removeAllEventListeners(inputElement) {

    if (!inputElement || !(inputElement instanceof HTMLElement)) {
        console.warn("The provided element is not valid.");
        return;
    }

    // Clone the element to remove all event listeners
    const clone = inputElement.cloneNode(true);

    // Replace the original element with the clone
    inputElement.replaceWith(clone);

    return clone; // Returns the clone if you want to reuse the element
}


// ----------------------------------------------------------
// Set all question schemas with customized user language
// ----------------------------------------------------------
function setQuestionSchemaLanguages(schemas) {

    console.log('Question schema customization settings for all question-kinds');

    schemas.questions.forEach(schema => {

        console.log(`Question schema customization settings for '${schema.kind}'`);

        if (schema.questionText)
            schema.questionText.label = translationse['question'][lang];

        if (schema.explanation)
            schema.explanation.label = translationse['explanation'][lang];

        if (schema.correction)
            schema.correction.label = translationse['correction'][lang];

        if (schema.affirmation)
            schema.affirmation.label = translationse['statement'][lang];

        if (schema.phrase)
            schema.phrase.label = translationse['phrase'][lang];

        if (schema.reference)
            schema.reference.label = translationse['phrase'][lang];

        if (schema.references) {
            if (schema.references.range)
                schema.references.range.label = translationse['reference'][lang];

            if (schema.references.text)
                schema.references.text.label = translationse['reference'][lang];
        }

        if (schema.sectionName)
            schema.sectionName.label = translationse['sectionName'][lang];

        if (schema.chapterName)
            schema.chapterName.label = translationse['chapterName'][lang];


        if (schema.kind === 'choices')
            setSchemaQuestionChoices(schema);
        else if (schema.kind === 'yesno' || schema.kind === 'select')
            setSchemaQuestionSelect(schema);
        else if (schema.kind === 'text')
            setSchemaQuestionTextbox(schema);
        else if (schema.kind === 'wordbox')
            setSchemaQuestionWordbox(schema);
        else if (schema.kind === 'finderror')
            setSchemaQuestionFindError(schema);
        else if (schema.kind === 'linelink')
            setSchemaQuestionLineLink(schema);
        else if (schema.kind === 'matrixcategory')
            setSchemaQuestionMatrixCategory(schema);
        else if (schema.kind === 'flow')
            setSchemaQuestionFlow(schema);
        else if (schema.kind === 'scrambled')
            setSchemaQuestionScrambled(schema);
        else if (schema.kind === 'intruder')
            setSchemaQuestionIntruder(schema);
    });
}


// ----------------------------------------------------------
// Applies the appropriate policy to the question based on
// its kind to ensure compliance. Sets a default non-compliance
// state to safeguard against missing policy handling.
// ----------------------------------------------------------
function applyQuestionDataPolicy(questionData, questionIndex) {

    // Set a default to prevent a question kind from being without any policy.
    questionData.policyCompliance = false;

    if (questionData.questionKind == 'choices')
        questionData.policyCompliance = choicesPolicy(questionData, 'scan');
    else if (questionData.questionKind == 'yesno' || questionData.questionKind == 'select')
        questionData.policyCompliance = selectPolicy(questionData, 'scan');
    else if (questionData.questionKind == 'text')
        questionData.policyCompliance = textboxPolicy(questionData, 'scan');
    else if (questionData.questionKind == 'wordbox')
        questionData.policyCompliance = wordboxPolicy(questionData, 'scan');
    else if (questionData.questionKind == 'finderror')
        questionData.policyCompliance = findErrorPolicy(questionData, 'scan');
    else if (questionData.questionKind == 'linelink')
        questionData.policyCompliance = lineLinkPolicy(questionData, 'scan');
    else if (questionData.questionKind == 'matrixcategory')
        questionData.policyCompliance = matrixCategoryPolicy(questionData, 'scan');
    else if (questionData.questionKind == 'flow')
        questionData.policyCompliance = flowPolicy(questionData, 'scan');
    else if (questionData.questionKind == 'scrambled')
        questionData.policyCompliance = scrambledPolicy(questionData, 'scan');
    else if (questionData.questionKind == 'intruder')
        questionData.policyCompliance = intruderPolicy(questionData, 'scan');

    reportExamCompliance();
}


// ----------------------------------------------------------
// Updates the progress bar and UI based on the percentage of
// compliant questions. Toggles visibility between progress 
// and validated - icon depending on progress value.
// ----------------------------------------------------------
function reportExamCompliance() {

    const ok = '../images/icons8/id-GSYoL5PjLpC8-size-30-color-008800-3e46e99b.png';
    const failed = '../images/icons8/id-GSYoL5PjLpC8-size-30-color-880000-29f37b7a.png';

    const validatedDiv = document.getElementById("exam-validated");

    const compliances = data.questions.filter(questionData => questionData.policyCompliance === true).length == data.questions.length;

    let src = compliances ? ok : failed;

    if (validatedDiv.src != src) // For performance
        validatedDiv.src = src;
}


// ----------------------------------------------------------
// Append a new empty question object from the question-kind
// ----------------------------------------------------------
function appendQuestionObject(kind) {

    const schema = schemas.questions.find(obj => obj["kind"] === kind);
    var questionData = {
        questionKind: kind,
        index: data.questions.length + 1,
        eTag: generateTimeETag()
    };

    if (schema.questionText) questionData.questionText = '';
    if (schema.explanation) questionData.explanation = '';
    if (schema.correction) questionData.correction = '';
    if (schema.affirmation) questionData.affirmation = '';
    if (schema.phrase) questionData.phrase = '';
    if (schema.reference) questionData.reference = '';

    if (schema.references) {
        questionData.references = [];

        if (schema.references.range)
            while (questionData.references.length < schema.references.range.minimum)
                questionData.references.push('');
    }

    if (schema.answers) {

        questionData.answers = [];

        if (schema.answers.range) {
            while (questionData.answers.length < schema.answers.range.minimum) {

                var answer = {};

                if (schema.answers.answerText) answer.answerText = "";
                if (schema.answers.reference) answer.reference = "";
                if (schema.answers.phrase) answer.phrase = "";
                if (schema.answers.references) answer.references = [];

                questionData.answers.push(answer);
            }
        }
    }

    data.questions.push(questionData);
    var parent = document.getElementById('examFormNo')
    renderQuestionsEditor([questionData], false);
    focusDiv(questionData.questionIndexNoDiv, parent)

    parent = document.getElementById('examFormQuestions')

    updateFilterPanel();
    focusDiv(questionData.questionWrapper, parent)

    markEditorModified();
}


// ---------------------------------------------------------------------
// Updates the global status, including whether the questions are valid 
// or not, and checks for missing chapter coverage.
// ---------------------------------------------------------------------
function updateStateBarAlerts() {

    // Clear the alerts within the state bar if no exam is loaded.
    if (data == null) {
        g_elements.chaptersAlert.style.display = 'none';
        g_elements.questionsAlert.style.display = 'none';
        g_elements.editingAlert.style.display = 'none';
        g_elements.edited = false;
        return;
    }

    g_elements.chaptersAlert.style.display = null;
    g_elements.questionsAlert.style.display = null;
    g_elements.editingAlert.style.display = null;

    let hasError = data.questions.some(q => q.policyHasError);
    let hasRemark = data.questions.some(q => q.policyHasRemark && !q.muted);


    // Questions
    if (hasError)
        g_elements.questionsAlert.style.backgroundColor = '#880000';
    else if (hasRemark)
        g_elements.questionsAlert.style.backgroundColor = '#777777';
    else
        g_elements.questionsAlert.style.backgroundColor = 'darkgreen';

    let tagQuestion = hasError ? 'err' : hasRemark ? 'rem' : 'ok';
    g_elements.questionsAlert.innerText = `${translationse['alertQuestions'][lang]} [${tagQuestion}]`;


    // Chapters
    const chapters = findMissingChapterIndices();
    if (chapters.missings.length > 0)
        g_elements.chaptersAlert.style.backgroundColor = '#9E5F26';
    else
        g_elements.chaptersAlert.style.backgroundColor = 'darkgreen';

    g_elements.chaptersAlert.innerText = `${translationse['alertChapters'][lang]} [${chapters.min}:${chapters.max}]`;
}


// ---------------------------------------------------------------------
// Marks the exam as modified by the user
// ---------------------------------------------------------------------
function markEditorModified() {

    edited = true;

    g_elements.editingAlert.innerText = translationse['alertEditing'][lang];
    g_elements.editingAlert.style.backgroundColor = '#9E5F26';
    g_elements.edited = true;

    g_elements.sessionAlert.style.backgroundColor = '#9E5F26';
    signalSessionCaching();
}


// ---------------------------------------------------------------------
// Marks the exam as saved by the user
// ---------------------------------------------------------------------
function markEditorSaved() {
    edited = false;
    g_elements.editingAlert.innerText = translationse['alertSaved'][lang];
    g_elements.editingAlert.style.backgroundColor = 'darkgreen';
    g_elements.edited = false;
}


// ---------------------------------------------------------------------
// Finds the missing covered chapters by questions.
// ---------------------------------------------------------------------
function findMissingChapterIndices() {

    // Extract and filter non-null chapter indices, then sort unique indices
    const uniqueSorted = [...new Set(data.questions
        .map(item => item.chapterIndex)
        .filter(index => index >= 0))] // Exclude null values
        .sort((a, b) => a - b);

    const missingIndices = [];

    for (let i = 0; i < uniqueSorted.length - 1; i++) {
        const current = uniqueSorted[i];
        const next = uniqueSorted[i + 1];

        // Check for missing indices between current and next
        for (let j = current + 1; j < next; j++) {
            missingIndices.push(j);
        }
    }

    let min = Math.min(...uniqueSorted);
    let max = Math.max(...uniqueSorted);

    return { missings: missingIndices, min, max };
}


let lastStatusBarSeverity = null;
let clearLastStatusBarErrorId = 0;
let disableAbsoluteId = 0;

// ---------------------------------------------------------------------
// Set the status bar text based on the current UI language
// ---------------------------------------------------------------------
function statusbarFromId(id, severity = 'info', optionalText = null) {
    if (disableAbsoluteId != 0) {
        clearTimeout(disableAbsoluteId);
        disableAbsoluteId = 0;
    }

    lastStatusBarSeverity = severity;

    function clearLastStatusBarError() {
        clearLastStatusBarErrorId = 0;
        if (lastStatusBarSeverity === 'error') {
            statusbarFromId('statusbarReady');
        }
    }

    g_elements.statusText.innerText = translationse[id][lang];

    if (optionalText != null) {
        g_elements.statusText.innerText += ' [' + optionalText.trim() + ']';
    }

    g_elements.statusText.style.color = severity === 'error' ? 'white' : 'black';
    g_elements.statusText.style.backgroundColor = severity === 'error'
        ? 'darkred'
        : severity === 'warning'
            ? 'darkorange'
            : '#ccc';

    if (clearLastStatusBarErrorId != 0) {
        clearTimeout(clearLastStatusBarErrorId);
    }

    if (severity === 'error') {
        clearLastStatusBarErrorId = setTimeout(clearLastStatusBarError, 10000);
    }

    function disableAbsolute() {
        g_elements.statusText.classList.remove('status-text-overlay');
        g_elements.statusText.style.position = null;
        disableAbsoluteId = 0;
    }

    g_elements.statusText.style.position = null;
    g_elements.statusText.classList.add('status-text-overlay');
    disableAbsoluteId = setTimeout(disableAbsolute, 5000);
}


// ---------------------------------------------------------------------
// Updates the button states within the toolbar
// ---------------------------------------------------------------------
function updateToolBarStates() {

    const save = document.getElementById('btn-save-exam');
    const filters = document.getElementById('reviewFilters');
    const textReview = document.getElementById('btn-text-review');
    const toggleView = document.getElementById('btn-toggle-view');
    const increase = document.getElementById('btn-decrease-text');
    const decrease = document.getElementById('btn-increase-text');
    const info = document.getElementById('btn-exam-info');

    if (data == null) {

        save.style.opacity = '0.6';
        filters.style.opacity = '0.6';
        textReview.style.opacity = '0.6';
        toggleView.style.opacity = '0.6';
        increase.style.opacity = '0.6';
        decrease.style.opacity = '0.6';
        info.style.opacity = '0.6';
    } else {

        save.style.opacity = '1';
        filters.style.opacity = '1';
        textReview.style.opacity = '1';
        toggleView.style.opacity = '1';
        increase.style.opacity = '1';
        decrease.style.opacity = '1';
        info.style.opacity = '1';
    }
}


// ---------------------------------------------------------------------
// Validates if the value is a guid such as : 
// 00000000-0000-0000-0000-000000000000
// ---------------------------------------------------------------------
function isValidGuid(value) {
    const guidRegex = /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/;
    return guidRegex.test(value);
}


// ---------------------------------------------------------------------
// Shows the exam-informations popup
// ---------------------------------------------------------------------
async function showExamInfoModal() {

    const containerInfo = document.getElementById('examInfoContainer');
    containerInfo.innerHTML = '';

    const containerScores = document.getElementById('examScoresContainer');
    containerScores.innerHTML = '';

    const validator = (input) => {
        if (input.checkValidity())
            input.style.border = "";
        else
            input.style.border = "2px solid #bb0000";
    };

    function addValue(keyId, value, copyclip) {

        const lineDiv = document.createElement('div');
        lineDiv.style.marginBottom = '5px';
        containerInfo.appendChild(lineDiv);

        const keyLbl = document.createElement('label');
        keyLbl.classList.add('popup-label');
        keyLbl.innerText = translationse[keyId][lang];
        lineDiv.appendChild(keyLbl);

        lineDiv.appendChild(document.createElement('div'))

        const valueLbl = document.createElement('label');
        valueLbl.innerText = value;
        valueLbl.style.userSelect = 'text';
        lineDiv.appendChild(valueLbl);

        if (copyclip) {
            const img = document.createElement('img');
            img.src = '../images/icons8/id-86216-size-16-color-000000-6246cb65.png';
            img.style.marginLeft = '5px';
            img.style.cursor = 'pointer';
            img.addEventListener('click', () =>
                navigator.clipboard.writeText(value)
                    .then(() => statusbarFromId('copiedToClipboard'))
                    .catch(err => statusbarFromId('copiedToClipboardFailed', 'error')));
            lineDiv.appendChild(img);
        }
    }

    function addCountdownOption() {

        const lineDiv = document.createElement('div');
        lineDiv.style.marginBottom = '5px';
        containerInfo.appendChild(lineDiv);

        const keyLbl = document.createElement('label');
        keyLbl.classList.add('popup-label');
        keyLbl.innerText = translationse['countdownOption'][lang];
        lineDiv.appendChild(keyLbl);

        lineDiv.appendChild(document.createElement('div'))

        lineDiv.innerHTML = lineDiv.innerHTML + `
            <select id="selExamCountdownOption" class="editInput" style="width: 100px;">
                <option value="optional">${translationse['countdown_optional'][lang]}</option>
                <option value="mandatory">${translationse['countdown_mandatory'][lang]}</option>
                <option value="none">${translationse['countdown_none'][lang]}</option>
            </select>`;

        lineDiv.innerHTML = lineDiv.innerHTML + `
            <select id="selExamCountdownDuration" class="editInput" style="width: 100px;">
                <option value="1">1min</option>
                <option value="15">0h15</option>
                <option value="30">0h30</option>
                <option value="45">0h45</option>
                <option value="60">1h00</option>
                <option value="80">1h20</option>
                <option value="90">1h30</option>
                <option value="100">1h40</option>
                <option value="120">2h00</option>
                <option value="150">2h30</option>
            </select>`;

        const duration = document.getElementById('selExamCountdownDuration');
        duration.addEventListener('input', () => validator(duration));
        duration.value = data.countdownMinutes;
        validator(duration);

        const option = document.getElementById('selExamCountdownOption');
        option.value = data.countdownOption;
        option.addEventListener('change', () => { duration.disabled = option.value == 'none'; });
        validator(option);

        duration.disabled = option.value == 'none';
    }

    function addScores() {
        console.log(data.scores);
        Object.keys(data.scores).forEach(key => {

            const lineDiv = document.createElement('div');
            lineDiv.style.marginBottom = '5px';
            lineDiv.style.display = 'flex';
            containerScores.appendChild(lineDiv);

            const keyLbl = document.createElement('div');
            keyLbl.classList.add('popup-label');
            keyLbl.innerText = translationse['kindLabel_' + key][lang];
            keyLbl.style.width = '160px';
            lineDiv.appendChild(keyLbl);

            const input = document.createElement('input');
            input.id = key;
            input.classList.add('examScoreValue');
            input.classList.add('editInput');
            input.type = 'number';
            input.style.width = '50px';
            input.min = 1;
            input.max = 5;
            input.step = 1;
            input.inputMode = 'numeric';
            input.setAttribute('inputmode', 'numeric');
            input.pattern = '[0-9]*';
            input.value = data.scores[key];
            input.addEventListener('input', () => {
                input.value = input.value.replace(/\D/g, '');
                validator(input);
            });
            input.addEventListener('keydown', (event) => {
                if (event.key === '-' || event.key === '+' || event.key === '.' || event.key.toLowerCase() === 'e')
                    event.preventDefault();
            });
            lineDiv.appendChild(input);
            validator(input);
        });
    }

    addValue('bookTitle', data.title, false);
    addValue('eid', data.eid, true);
    addValue('version', data.version, false);
    addValue('bid', data.bid, true);
    addValue('author', data.userId, false);
    addValue('lastUpdate', data.date, false);
    addCountdownOption();
    addScores();

    document.getElementById('exam-settings-error').innerText = '';

    const modal = document.getElementById('examInfoModal');
    modal.style.display = 'block';
}


// ----------------------------------------------------------
// Hide/Cancel the exam-informations popup
// ----------------------------------------------------------
async function hideExamInfoModal() {

    const modal = document.getElementById('examInfoModal');
    modal.style.display = 'none';
}


// ----------------------------------------------------------
// Confirms the exam-informations popup
// ----------------------------------------------------------
async function confirmExamInfoModal() {

    let countdownOption = document.getElementById('selExamCountdownOption');
    let selExamCountdownDuration = document.getElementById('selExamCountdownDuration');
    const inputs = document.querySelectorAll('input.examScoreValue');

    let areScoreValids = Array.from(inputs).every(input => input.checkValidity());

    if (countdownOption.checkValidity() && selExamCountdownDuration.checkValidity() && areScoreValids == true) {

        hideExamInfoModal();

        data.countdownOption = countdownOption.value;
        data.countdownMinutes = selExamCountdownDuration.value;

        inputs.forEach(input => data.scores[input.id] = input.value);

        statusbarFromId('examSettingsModified');
        markEditorModified();
    } else {
        document.getElementById('exam-settings-error').innerText = translationse['invalidExamSettings'][lang];
    }
}


// ----------------------------------------------------------
// Starts the transaction monitoring of question-review
// ----------------------------------------------------------
function startReviewingMonitor() {
    reviewingIntervalId = setInterval(() => getReviewExamState(), 3000);
}


// ----------------------------------------------------------
// Stops the transaction monitoring of question-review
// ----------------------------------------------------------
function stopReviewingMonitor() {

    if (reviewingIntervalId == 0)
        return;

    clearInterval(reviewingIntervalId);
    reviewingIntervalId = 0;
}

function aredif(a, b) {
    return (a ? a.trim() : null) != (b ? b.trim() : null);
}


// ----------------------------------------------------------
// Shows the popup windows
// ----------------------------------------------------------
function showGenericModal(title, text) {

    document.getElementById('genericModalTitle').innerText = title;
    document.getElementById('genericModalText').innerText = text;
    document.getElementById('genericModal').style.display = 'block';
}


// ----------------------------------------------------------
// Warns the user when the editor viewport is too small.
// ----------------------------------------------------------
function showSmallScreenEditorWarning() {

    const storageKey = 'exameditor.smallScreenEditorWarning.dismissed';

    try {
        if (localStorage.getItem(storageKey) === 'true')
            return;
    } catch {
        // Keep showing the warning when local storage is unavailable.
    }

    showGenericModal(
        translationse['smallScreenEditorWarningTitle'][lang],
        translationse['smallScreenEditorWarningText'][lang]);

    const container = document.getElementById('genericModalText');
    const option = document.createElement('span');
    option.classList.add('editor-warning-checkbox-container');

    const checkbox = document.createElement('input');
    checkbox.id = 'smallScreenEditorWarningDismiss';
    checkbox.type = 'checkbox';
    checkbox.classList.add('editor-warning-checkbox');
    checkbox.addEventListener('change', () => {
        if (!checkbox.checked)
            return;

        try {
            localStorage.setItem(storageKey, 'true');
        } catch {
            // Ignore local storage failures; the modal can still be closed.
        }
    });

    const label = document.createElement('label');
    label.setAttribute('for', checkbox.id);
    label.innerText = translationse['smallScreenEditorWarningDontRemind'][lang];

    option.appendChild(checkbox);
    option.appendChild(label);
    container.appendChild(option);
}


// ----------------------------------------------------------
// Closes the popup windows
// ----------------------------------------------------------
function closeGenericModal() {

    document.getElementById('genericModal').style.display = 'none';
}
