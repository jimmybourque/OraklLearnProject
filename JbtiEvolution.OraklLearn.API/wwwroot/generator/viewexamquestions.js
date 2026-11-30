let weightings = [1, 2, 3, 4, 5];


// ----------------------------------------------
// Create the view for easy level question types
// ----------------------------------------------
function renderExamQuestionHeader() {

    const container = createUserInputsView('viewQuestionWeighing');

    const header = document.createElement('div');
    header.classList.add('view-description');
    header.innerText = translationsbd['viewQuestionWeighingHeader'][lang];
    container.appendChild(header);

    const error = document.createElement('div');
    error.classList.add('error-input-message');
    error.id = 'viewQuestionLevels-error';
    error.style.width = `calc(100% - 3px)`;
    container.appendChild(error);

    return container;
}


// ----------------------------------------------
// Create the view for easy level question types
// ----------------------------------------------
function renderExamQuestionLevel1() {

    const container = createUserInputsView('viewQuestionLevel1');
    let enabled = getLocalStorageItem(settingsPrefix1 + 'chkExamEasyQuestions', 'true');


    var isChecked = getLocalStorageItem(dataExamQuestionPrefix + 'chkQuestionSelect', enabled) == 'true';
    var selection = getLocalStorageItem(dataExamQuestionPrefix + 'selQuestionSelect', '2');

    container.appendChild(createInputCheckboxWithSelect('QuestionSelect', 'questionType_Select',
        '140px', weightings, isChecked, selection));


    isChecked = getLocalStorageItem(dataExamQuestionPrefix + 'chkQuestionChoices', enabled) == 'true';
    selection = getLocalStorageItem(dataExamQuestionPrefix + 'selQuestionChoices', '3');

    container.appendChild(createInputCheckboxWithSelect('QuestionChoices', 'questionType_Choices',
        '140px', weightings, isChecked, selection));


    isChecked = getLocalStorageItem(dataExamQuestionPrefix + 'chkQuestionYesNo', enabled) == 'true';
    selection = getLocalStorageItem(dataExamQuestionPrefix + 'selQuestionYesNo', '1');

    container.appendChild(createInputCheckboxWithSelect('QuestionYesNo', 'questionType_YesNo',
        '140px', weightings, isChecked, selection));


    isChecked = getLocalStorageItem(dataExamQuestionPrefix + 'chkQuestionIntruder', enabled) == 'true';
    selection = getLocalStorageItem(dataExamQuestionPrefix + 'selQuestionIntruder', '2');

    container.appendChild(createInputCheckboxWithSelect('QuestionIntruder', 'questionType_Intruder',
        '140px', weightings, isChecked, selection));


    return container;
}


// ----------------------------------------------
// Save the user selections data about easy question types.
// ----------------------------------------------
function saveExamQuestionLevel1Data() {

    localStorage.setItem(dataExamQuestionPrefix + 'chkQuestionSelect', document.getElementById('chkQuestionSelect').checked);
    localStorage.setItem(dataExamQuestionPrefix + 'selQuestionSelect', document.getElementById('selQuestionSelect').value);

    localStorage.setItem(dataExamQuestionPrefix + 'chkQuestionChoices', document.getElementById('chkQuestionChoices').checked);
    localStorage.setItem(dataExamQuestionPrefix + 'selQuestionChoices', document.getElementById('selQuestionChoices').value);

    localStorage.setItem(dataExamQuestionPrefix + 'chkQuestionYesNo', document.getElementById('chkQuestionYesNo').checked);
    localStorage.setItem(dataExamQuestionPrefix + 'selQuestionYesNo', document.getElementById('selQuestionYesNo').value);

    localStorage.setItem(dataExamQuestionPrefix + 'chkQuestionIntruder', document.getElementById('chkQuestionIntruder').checked);
    localStorage.setItem(dataExamQuestionPrefix + 'selQuestionIntruder', document.getElementById('selQuestionIntruder').value);
}


// ----------------------------------------------
// Create the view for moderated level question types
// ----------------------------------------------
function renderExamQuestionLevel2() {

    const container = createUserInputsView('viewQuestionLevel2');
    let enabled = getLocalStorageItem(settingsPrefix1 + 'chkExamModeratedQuestions', 'true');


    var isChecked = getLocalStorageItem(dataExamQuestionPrefix + 'chkQuestionFindError', enabled) == 'true';
    var selection = getLocalStorageItem(dataExamQuestionPrefix + 'selQuestionFindError', '3');

    container.appendChild(createInputCheckboxWithSelect('QuestionFindError', 'questionType_FindError',
        '140px', weightings, isChecked, selection));


    isChecked = getLocalStorageItem(dataExamQuestionPrefix + 'chkQuestionScrambled', enabled) == 'true';
    selection = getLocalStorageItem(dataExamQuestionPrefix + 'selQuestionScrambled', '5');

    container.appendChild(createInputCheckboxWithSelect('QuestionScrambled', 'questionType_Scrambled',
        '140px', weightings, isChecked, selection));


    isChecked = getLocalStorageItem(dataExamQuestionPrefix + 'chkQuestionWordbox', enabled) == 'true';
    selection = getLocalStorageItem(dataExamQuestionPrefix + 'selQuestionWordbox', '4');

    container.appendChild(createInputCheckboxWithSelect('QuestionWordbox', 'questionType_Wordbox',
        '140px', weightings, isChecked, selection));


    return container;
}


// ----------------------------------------------
// Save the user selections data about moderated question types.
// ----------------------------------------------
function saveExamQuestionLevel2Data() {

    localStorage.setItem(dataExamQuestionPrefix + 'chkQuestionFindError', document.getElementById('chkQuestionFindError').checked);
    localStorage.setItem(dataExamQuestionPrefix + 'selQuestionFindError', document.getElementById('selQuestionFindError').value);

    localStorage.setItem(dataExamQuestionPrefix + 'chkQuestionScrambled', document.getElementById('chkQuestionScrambled').checked);
    localStorage.setItem(dataExamQuestionPrefix + 'selQuestionScrambled', document.getElementById('selQuestionScrambled').value);

    localStorage.setItem(dataExamQuestionPrefix + 'chkQuestionWordbox', document.getElementById('chkQuestionWordbox').checked);
    localStorage.setItem(dataExamQuestionPrefix + 'selQuestionWordbox', document.getElementById('selQuestionWordbox').value);
}


// ----------------------------------------------
// Create the view for hard level question types
// ----------------------------------------------
function renderExamQuestionLevel3() {

    const container = createUserInputsView('viewQuestionLevel3');
    let enabled = getLocalStorageItem(settingsPrefix1 + 'chkExamHardQuestions', 'true');


    var isChecked = getLocalStorageItem(dataExamQuestionPrefix + 'chkQuestionText', enabled) == 'true';
    var selection = getLocalStorageItem(dataExamQuestionPrefix + 'selQuestionText', '5');

    container.appendChild(createInputCheckboxWithSelect('QuestionText', 'questionType_Text',
        '140px', weightings, isChecked, selection));


    isChecked = getLocalStorageItem(dataExamQuestionPrefix + 'chkQuestionLineLink', enabled) == 'true';
    selection = getLocalStorageItem(dataExamQuestionPrefix + 'selQuestionLineLink', '4');

    container.appendChild(createInputCheckboxWithSelect('QuestionLineLink', 'questionType_LineLink',
        '140px', weightings, isChecked, selection));


    isChecked = getLocalStorageItem(dataExamQuestionPrefix + 'chkQuestionFlow', enabled) == 'true';
    selection = getLocalStorageItem(dataExamQuestionPrefix + 'selQuestionFlow', '4');

    container.appendChild(createInputCheckboxWithSelect('QuestionFlow', 'questionType_Flow',
        '140px', weightings, isChecked, selection));


    isChecked = getLocalStorageItem(dataExamQuestionPrefix + 'chkQuestionMatrixCategory', enabled) == 'true';
    selection = getLocalStorageItem(dataExamQuestionPrefix + 'selQuestionMatrixCategory', '4');

    container.appendChild(createInputCheckboxWithSelect('QuestionMatrixCategory', 'questionType_MatrixCategory',
        '140px', weightings, isChecked, selection));


    return container;
}


// ----------------------------------------------
// Save the user selections data about hard question types.
// ----------------------------------------------
function saveExamQuestionLevel3Data() {

    localStorage.setItem(dataExamQuestionPrefix + 'chkQuestionText', document.getElementById('chkQuestionText').checked);
    localStorage.setItem(dataExamQuestionPrefix + 'selQuestionText', document.getElementById('selQuestionText').value);

    localStorage.setItem(dataExamQuestionPrefix + 'chkQuestionLineLink', document.getElementById('chkQuestionLineLink').checked);
    localStorage.setItem(dataExamQuestionPrefix + 'selQuestionLineLink', document.getElementById('selQuestionLineLink').value);

    localStorage.setItem(dataExamQuestionPrefix + 'chkQuestionFlow', document.getElementById('chkQuestionFlow').checked);
    localStorage.setItem(dataExamQuestionPrefix + 'selQuestionFlow', document.getElementById('selQuestionFlow').value);

    localStorage.setItem(dataExamQuestionPrefix + 'chkQuestionMatrixCategory', document.getElementById('chkQuestionMatrixCategory').checked);
    localStorage.setItem(dataExamQuestionPrefix + 'selQuestionMatrixCategory', document.getElementById('selQuestionMatrixCategory').value);
}


// ----------------------------------------------
// Validate the minimum required checked question types.
// ----------------------------------------------
function validExamQuestionLevelsData() {

    const options = ['chkQuestionSelect', 'chkQuestionChoices', 'chkQuestionYesNo', 'chkQuestionIntruder',
        'chkQuestionFindError', 'chkQuestionScrambled', 'chkQuestionWordbox', 'chkQuestionText',
        'chkQuestionLineLink', 'chkQuestionFlow', 'chkQuestionMatrixCategory'];


    let count = options.filter(id => document.getElementById(id).checked).length;
    const min = 4;


    if (count < min) {

        const error = document.getElementById('viewQuestionLevels-error');
        error.innerText = translationsbd['requiresMinCheckedQuestions'][lang].replace('{min}', min);
        error.style.display = 'block';

        window.scrollTo(0, 0);
        view.scrollTo(0, 0);

        return false;
    }

    return true;
}