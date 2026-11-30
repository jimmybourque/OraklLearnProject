let matrixCategoryAddButtonWidth = '28px';
let matrixCategoryRowElements = [];


// ----------------------------------------------------------
// Set the schema with customized user language
// ----------------------------------------------------------
function setSchemaQuestionMatrixCategory(schema) {

    schema.references.range.label = translationse['categories'][lang];
    schema.references.text.label = translationse['category'][lang];

    schema.answers.range.label = translationse['subjects'][lang];
    schema.answers.answerText.label = translationse['subject'][lang];

    schema.answers.references.range.label = translationse['categories'][lang];
    schema.answers.references.text.label = translationse['category'][lang];
}


// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionMatrixCategoryEditor(questionData, questionWrapper, questionIndex, kindTitle) {

    kindTitle.innerText = 'Compléter la matrice de correspondances';

    const headerDiv = document.createElement('div');
    headerDiv.classList.add('editLabel');
    headerDiv.classList.add("text");
    headerDiv.style.fontSize = questionWrapper.style.fontSize;
    headerDiv.innerText = translationse['matrixCategoryTitle'][lang];
    questionWrapper.appendChild(headerDiv);

    const helpDiv = document.createElement('div');
    helpDiv.classList.add('helpLabel');
    helpDiv.classList.add("text");
    helpDiv.style.fontSize = questionWrapper.style.fontSize;
    helpDiv.innerText = translationse['matrixCategoryHelp'][lang];
    questionWrapper.appendChild(helpDiv);


    const matrixDiv = document.createElement('div');
    matrixDiv.classList.add('matrixContainer');
    matrixDiv.style.gridTemplateRows = 1;
    matrixDiv.classList.add('matrixRadius');
    matrixDiv.style.position = 'relative';
    questionWrapper.appendChild(matrixDiv);


    const emptyTopLeftDiv = document.createElement('div');
    matrixDiv.appendChild(emptyTopLeftDiv);


    // Add categories
    const previousReferencesETag = questionData.referencesETag || [];
    questionData.referencesETag = questionData.references.map(category => {
        const existing = previousReferencesETag.find(categoryData => categoryData.value === category);
        return existing || { eTag: generateTimeETag(), value: category };
    });
    questionData.referencesETag.forEach((categoryData, categoryIndex) => {

        const categoryDiv = createMatrixColumn(categoryData, questionData, questionIndex, matrixDiv);
        matrixDiv.appendChild(categoryDiv);
    });

    const addCategoryButton = createAddAnswerButton(matrixDiv, '0px',
        () => {
            if (matrixCategoryPolicy(questionData, 'addCategory')) {
                appendMatrixCategory(questionWrapper, questionIndex, questionData, matrixDiv);
                matrixCategoryPolicy(questionData, 'edit');
            }
        });

    addCategoryButton.style.alignItems = 'flex-start';

    // > The id is used by the appendMatrixCategory function
    addCategoryButton.setAttribute('data-category', true);


    // Add subjects
    createAddAnswerButton(questionWrapper, '1px',
        () => {
            if (matrixCategoryPolicy(questionData, 'add')) {
                createMatrixRow(questionWrapper, questionIndex, questionData, null, matrixDiv);
                matrixCategoryPolicy(questionData, 'edit');
            }
        });

    questionData.answers.forEach((answerData) =>
        createMatrixRow(questionWrapper, questionIndex, questionData, answerData, matrixDiv));
}


// -------------------------------------------------------------------------
// Add an empty category
// -------------------------------------------------------------------------
function appendMatrixCategory(questionWrapper, questionIndex, questionData, matrixDiv) {

    let addBtn = questionWrapper.querySelector('[data-category=true]');

    var categoryData = { eTag: generateTimeETag(), value: '' };
    questionData.referencesETag.push(categoryData);
    questionData.references.push('');

    // Add the category header
    const headerDiv = createMatrixColumn(categoryData, questionData, questionIndex, matrixDiv);
    matrixDiv.insertBefore(headerDiv, addBtn);

    // Add a checkbox for each subject (row)
    questionData.answers.forEach((answerData) => {

        let buttonDiv = document.querySelector(`[data-remove-button-etag="${answerData.eTag}"]`);

        const checkboxDiv = createMatrixCell(questionWrapper, questionIndex, questionData, answerData, categoryData);

        // Insert the new checkbox before the delete button
        matrixDiv.insertBefore(checkboxDiv, buttonDiv);

        answerData.rowElements.push(checkboxDiv);
    });
}


// -------------------------------------------------------------------------
// Add a category and a checkbox for each subject.
// Can be an already defined or a new category.
// -------------------------------------------------------------------------
function createMatrixColumn(categoryData, questionData, questionIndex, matrixDiv) {

    // Add a category column
    let colDef = 'auto '.repeat(questionData.references.length + 1 /* include the subject column */)
        + ' ' + matrixCategoryAddButtonWidth;
    matrixDiv.style.gridTemplateColumns = colDef;


    const titleDiv = document.createElement('div');
    // > The id used by the appendMatrixCategory function
    titleDiv.classList.add('matrixHeader');
    titleDiv.style.marginRight = '70px';

    if (titleDiv.childElementCount > 0) {
        const br = document.createElement('br');
        titleDiv.appendChild(br);
    }

    var updateValue = (value) => {
        categoryData.value = value.trim();
        refreshAllAnswerDataReferences(questionData);
        matrixCategoryPolicy(questionData, 'edit');
    }

    const categoryText = document.createElement('input');
    categoryText.type = 'text'
    categoryText.value = categoryData.value;
    categoryText.classList.add("text");
    categoryText.classList.add("editInput");
    categoryText.style.paddingTop = '2px';
    categoryText.style.paddingLeft = '5px';
    categoryText.style.width = '100%';
    categoryText.placeholder = translationse['category'][lang];
    categoryText.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    titleDiv.appendChild(categoryText);

    const container = document.createElement('div');
    container.appendChild(titleDiv);

    addRemoveMatrixColButton(titleDiv, questionData, questionIndex, categoryData,
        matrixDiv, container);

    addTextReplacement(questionData, container, categoryText,
        'text-review-category', updateValue);

    return container;
}


// ----------------------------------------------------------
// Adds the remove category button
// ----------------------------------------------------------
function addRemoveMatrixColButton(wrapper, questionData, questionIndex, categoryData, matrixDiv, categoryDiv) {

    const removeButton = document.createElement('img');
    removeButton.src = '../images/icons8/id-4887-size-18-color-000000-bb9a3e90.png';
    removeButton.style.marginLeft = '-3px';
    removeButton.style.cursor = 'pointer';
    removeButton.style.transform = 'rotate(90deg)';

    // Remove the data object when the user clicks the delete button
    removeButton.addEventListener('click', (e) => {

        if (matrixCategoryPolicy(questionData, 'delCategory')) {
            matrixDiv.removeChild(categoryDiv);
            removeMatrixCol(questionData, questionIndex, categoryData, matrixDiv);
            matrixCategoryPolicy(questionData, 'edit');
        }
    });

    wrapper.appendChild(removeButton);
}


// -------------------------------------------------------------------------
// Remove a category and all checkboxes related to it (for each line)
// -------------------------------------------------------------------------
function removeMatrixCol(questionData, questionIndex, categoryData, matrixDiv) {

    questionData.referencesETag = questionData.referencesETag.filter(cat => cat.eTag != categoryData.eTag);
    questionData.references.splice(questionData.references.length - 1);

    // Remove a category column
    let colDef = 'auto '.repeat(questionData.references.length + 1 /* include the subject column */)
        + ' ' + matrixCategoryAddButtonWidth;
    matrixDiv.style.gridTemplateColumns = colDef;

    // Removes checkboxes linked to the category
    const checkboxDivs = document.querySelectorAll(`[data-category-etag="${categoryData.eTag}"]`);
    checkboxDivs.forEach((checkboxDiv) => matrixDiv.removeChild(checkboxDiv));

    // Remove all checkboxDivs from the rowElements array of all answers
    // The divs contains the checkboxes in the column to be removed
    questionData.answers.forEach((answerData) => {
        answerData.rowElements = answerData.rowElements.filter(rowElement =>
            rowElement.getAttribute('data-category-etag') != categoryData.eTag);
    });

    refreshAllAnswerDataReferences(questionData);
}


// -------------------------------------------------------------------------
// A row contains the subject's text and checkboxes for each category.
// -------------------------------------------------------------------------
function createMatrixRow(questionWrapper, questionIndex, questionData, answerData, matrixDiv) {

    // Creates a new object on adding action
    if (answerData == null) {
        answerData = {
            answerText: '',
            references: [],
            referencesETag: [],
            isValid: false,
            eTag: generateTimeETag(),
            rowElements: []
        };

        questionData.answers.push(answerData);
    } else {
        if (!answerData.eTag)
            answerData.eTag = generateTimeETag();
        answerData.rowElements = [];
        answerData.referencesETag = [];

        // Add etag for each related category (reference) for the subject (answer)
        answerData.references.forEach(aRef => {

            let categoryFound = questionData.referencesETag.find(qRef => qRef.value == aRef);

            if (categoryFound)
                answerData.referencesETag.push(categoryFound);
        });
    }

    const textContainer = document.createElement('div');
    textContainer.classList.add('matrixRowTitle');
    textContainer.classList.add('matrixRadius');
    textContainer.style.display = 'grid';
    textContainer.style.width = 'calc(100% - 5px)';
    textContainer.style.boxSizing = 'border-box';
    textContainer.style.paddingLeft = '5px';
    textContainer.style.paddingRight = '5px';
    matrixDiv.appendChild(textContainer);

    var updateValue = (value) => {
        answerData.answerText = value.trim();
        matrixCategoryPolicy(questionData, 'edit');
    }

    const subjectText = document.createElement('input');
    subjectText.type = 'text'
    subjectText.classList.add("text");
    subjectText.classList.add("editInput");
    subjectText.style.backgroundColor = '#fff';
    subjectText.placeholder = translationse['subject'][lang];
    subjectText.value = answerData.answerText;
    subjectText.style.boxSizing = 'border-box';
    subjectText.style.width = '100%';
    subjectText.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    textContainer.appendChild(subjectText);

    addTextReplacement(questionData, textContainer, subjectText,
        `text-review-answer-${answerData.eTag}`, updateValue);

    answerData.rowElements.push(textContainer);


    // Add checkboxes for each category
    questionData.referencesETag.forEach((categoryData) => {

        const checkDiv = createMatrixCell(questionWrapper, questionIndex, questionData, answerData, categoryData);

        matrixDiv.style.gridTemplateRows = matrixDiv.style.gridTemplateRows + 1;

        matrixDiv.appendChild(checkDiv);
        answerData.rowElements.push(checkDiv);
    });

    addRemoveMatrixRowButton(matrixDiv, questionData, answerData)
};



// ----------------------------------------------------------
// Adds the remove answer button
// ----------------------------------------------------------
function addRemoveMatrixRowButton(wrapper, questionData, answerData) {

    const container = document.createElement('div');
    container.setAttribute('data-remove-button-etag', answerData.eTag);
    container.classList.add('matrixCell');
    container.classList.add('matrixRadius');
    container.style.borderWidth = '0px';

    const removeLine = document.createElement('img');
    removeLine.src = '../images/icons8/id-4887-size-18-color-000000-bb9a3e90.png';
    removeLine.style.marginLeft = '4px';
    removeLine.style.cursor = 'pointer';

    answerData.rowElements.push(container);

    // Remove the data object when the user clicks the delete button
    removeLine.addEventListener('click', () => {

        if (matrixCategoryPolicy(questionData, 'del')) {

            answerData.rowElements.forEach(element => wrapper.removeChild(element));
            questionData.answers = questionData.answers.filter(ans => ans.eTag != answerData.eTag);
            matrixCategoryPolicy(questionData, 'edit');
        }
    });

    container.appendChild(removeLine);
    wrapper.appendChild(container);
}


// -------------------------------------------------------------------------
// A cell creation contains a checkbox
// -------------------------------------------------------------------------
function createMatrixCell(questionWrapper, questionIndex, questionData, answerData, categoryData) {

    const checkDiv = document.createElement('div');
    checkDiv.setAttribute('data-answer-etag', answerData.eTag);
    checkDiv.setAttribute('data-category-etag', categoryData.eTag);
    checkDiv.classList.add('matrixCell');
    checkDiv.classList.add('matrixRadius');

    const check = document.createElement('input');
    check.classList.add('matrixCheckbox');
    check.classList.add('input-checkbox');
    check.classList.add("user-input");
    check.type = 'checkbox';

    const index = answerData.referencesETag.findIndex(aRef => aRef.eTag === categoryData.eTag);
    check.checked = index !== -1;

    if (check.checked) {
        check.classList.add("correct");
    }

    refreshAnswerDataReferences(questionData, answerData);


    check.addEventListener('click', () => {

        if (check.checked) {
            answerData.referencesETag.push(categoryData);
            check.classList.add("correct");
        } else {
            const index = answerData.referencesETag.findIndex(aRef => aRef.eTag === categoryData.etag);
            answerData.referencesETag.splice(index, 1);

            check.classList.remove("correct");
        }

        // Refresh the list references array
        refreshAnswerDataReferences(questionData, answerData);

        matrixCategoryPolicy(questionData, 'edit');
    });

    checkDiv.appendChild(check);

    if (questionData.references.includes(questionData.value))
        check.setAttribute('data-valid', 'yes');
    else
        check.setAttribute('data-valid', 'no');

    return checkDiv;
}


// -------------------------------------------------------------------------
// For all answers: 
// Refresh all links between answer.references and question.references
// -------------------------------------------------------------------------
function refreshAllAnswerDataReferences(questionData) {

    // Refresh the categories values at question level
    questionData.references = [];
    questionData.referencesETag.forEach((qRef) => questionData.references.push(qRef.value));

    console.warn('refreshing cached data');

    // Refresh the category-links values at the answer level
    questionData.answers.forEach(answerData => {
        refreshAnswerDataReferences(questionData, answerData);
    });
}


// -------------------------------------------------------------------------
// For a specific answer: 
// Refresh links between answer.references and question.references
// -------------------------------------------------------------------------
function refreshAnswerDataReferences(questionData, answerData) {

    answerData.references = [];

    // Collect indices of elements to remove
    const toRemoveIndices = [];
    answerData.referencesETag.forEach((aRef, aRefIndex) => {

        const categoryData = questionData.referencesETag.find(qRef => qRef.eTag === aRef.eTag);

        if (categoryData) {
            //console.log('added to answerData.references');
            answerData.references.push(categoryData.value);
        } else {
            //console.log('marked for removal from answerData.referencesETag');
            toRemoveIndices.push(aRefIndex);
        }
    });

    // Remove elements marked for deletion in reverse order
    toRemoveIndices.reverse().forEach(index => {
        answerData.referencesETag.splice(index, 1);
    });

    //console.log('answerData.references: ' + JSON.stringify(answerData.references));
}


// -------------------------------------------------------------------------
// Data policy adding/removing/editing a selection item
// -------------------------------------------------------------------------
function matrixCategoryPolicy(questionData, action) {

    markEditorModified();

    const schema = schemas.questions.find(obj => obj["kind"] === questionData.questionKind);
    schema.answers.references.text.label = translationse["checkbox"][lang];
    schema.answers.references.range.label = translationse["checkbox"][lang];


    let messages = [];
    let addFailed = false;
    let delFailed = false;

    if ((action == 'addCategory' || action == 'delCategory') &&
        schema.references != null && schema.references.range != null) {

        if (questionData.references == null) {
            addQuestionNotification(null, translationse["referencesMissingArray"][lang],
                messages, 'warning');
            return false;
        }

        if (action == 'addCategory' && questionData.references.length == schema.references.range.maximum) {
            addQuestionNotification(null, translationse['arrayCountMax'][lang]
                .replace('{label}', schema.references.range.label.toLowerCase())
                .replace('{maximum}', schema.references.range.maximum),
                messages, 'warning');
            addFailed = true;
            action = 'add';
        }

        if (action == 'delCategory' && questionData.references.length == schema.references.range.minimum) {
            addQuestionNotification(null, translationse['arrayCountMin'][lang]
                .replace('{label}', schema.references.range.label.toLowerCase())
                .replace('{minimum}', schema.references.range.minimum),
                messages, 'warning');
            delFailed = true;
            action = 'del';
        }
    }

    return isQuestionPolicyCompliance(questionData, action,
        schema, messages, addFailed, delFailed, false);
}


// ----------------------------------------------------------
// After reviewing the question texts generated by AI, display 
// all the texts to the user. Each text is displayed below its 
// corresponding input.
// ----------------------------------------------------------
function fillTextReviewMatrixCategory(reviewedQuestion, questionData) {

    const categoryContainers = questionData.questionWrapper.querySelectorAll('[id="text-review-category"]')
    const categoryTexts = questionData.questionWrapper.querySelectorAll('[id="text-review-category-text"]')

    if (!reviewedQuestion.references) {
        console.warn(`MatrixCategory: Question ${questionData.index} does not have references`);
        return;
    }

    if (reviewedQuestion.references.length != categoryContainers.length ||
        reviewedQuestion.references.length != categoryTexts.length) {
        console.warn('`MatrixCategory: collection sizes do not match');
        return;
    }

    for (let i = 0; i < reviewedQuestion.references.length; i++) {

        if (aredif(questionData.references[i], reviewedQuestion.references[i])) {

            categoryContainers[i].style.display = 'block';
            categoryTexts[i].innerText = reviewedQuestion.references[i];
        }
    }

    reviewedQuestion.answers.forEach(reviewedAnswer => {

        const answerData = questionData.answers.find(ans => ans.eTag == reviewedAnswer.eTag);

        if (aredif(answerData.answerText, reviewedAnswer.answerText))
            setReviewedText(questionData, `text-review-answer-${reviewedAnswer.eTag}`, reviewedAnswer.answerText);
    })
}
