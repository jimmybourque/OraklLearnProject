// ----------------------------------------------------------
// Handles the review filter menu interaction, applies the 
// selected filter mode, updates the UI, and logs the 
// active mode.
// ----------------------------------------------------------
function menuFilterReviewEditor(mode) {

    if (data == null) return;

    console.log('menuFilterReviewEditor fired');

    const menu = document.getElementById('menu-filters');
    menu.style.display = 'none';

    let activeMode = filterReviewEditor(mode);

    const menuFilterFlagged = document.getElementById('menuFilterFlagged');
    const menuFilterMuted = document.getElementById('menuFilterMuted');
    const menuFilterCorrect = document.getElementById('menuFilterCorrect');
    const menuFilterIncorrect = document.getElementById('menuFilterIncorrect');
    const menuFilterRemark = document.getElementById('menuFilterRemark');
    const menuFilterToReview = document.getElementById('menuFilterToReview');
    const btnFilters = document.getElementById('btn-filters');

    menuFilterFlagged.setAttribute('data-activated', false);
    menuFilterMuted.setAttribute('data-activated', false);
    menuFilterCorrect.setAttribute('data-activated', false);
    menuFilterIncorrect.setAttribute('data-activated', false);
    menuFilterRemark.setAttribute('data-activated', false);
    menuFilterToReview.setAttribute('data-activated', false);
    btnFilters.setAttribute('data-activated', false);

    if (activeMode == 'correct') {
        btnFilters.setAttribute('data-activated', true);
        menuFilterCorrect.setAttribute('data-activated', true);
    } else if (activeMode == 'incorrect') {
        btnFilters.setAttribute('data-activated', true);
        menuFilterIncorrect.setAttribute('data-activated', true);
    } else if (activeMode == 'flagged') {
        btnFilters.setAttribute('data-activated', true);
        menuFilterFlagged.setAttribute('data-activated', true);
    } else if (activeMode == 'muted') {
        btnFilters.setAttribute('data-activated', true);
        menuFilterMuted.setAttribute('data-activated', true);
    } else if (activeMode == 'remark') {
        btnFilters.setAttribute('data-activated', true);
        menuFilterRemark.setAttribute('data-activated', true);
    } else if (activeMode == 'toreview' || activeMode == 'reviewed') {
        btnFilters.setAttribute('data-activated', true);
        menuFilterToReview.setAttribute('data-activated', true);
    }

    console.log(`Filtering mode: ${activeMode}`);
}


// ---------------------------------------------------------
// Creation of the burger button and its options menu
// ---------------------------------------------------------
function createEditorMenuQuestions(questionData) {

    // Relative container (to position the menu absolutely)
    const container = document.createElement('div');
    container.style.position = 'relative';
    container.style.display = 'flex';
    container.style.marginLeft = 'auto';	// Push the container to the right

    const menu = createQuestionOptionsMenuEditor(questionData);
    const burgerButton = createBurgerButtonEditor();


    // Toggle the menu on click of the burger button
    burgerButton.addEventListener('click', (e) => {
        e.stopPropagation();

        hideMenusEditor();
        menu.style.display = (menu.style.display === 'none' ? 'block' : 'none');
    });


    // Close the menu if clicked elsewhere in the wrapper
    questionData.questionWrapper.addEventListener('click', () => hideMenusEditor());


    // Flag container
    const flagContainer = document.createElement('div');
    flagContainer.setAttribute('data-id', 'question-flag');
    flagContainer.style.marginLeft = '10px';
    flagContainer.style.display = 'none';
    container.appendChild(flagContainer);


    // Mute container
    const muteContainer = document.createElement('div');
    muteContainer.setAttribute('data-id', 'question-mute');
    muteContainer.style.marginLeft = '10px';
    muteContainer.style.display = 'none';
    container.appendChild(muteContainer);

    // To be reviewed container
    const toReviewContainer = document.createElement('div');
    toReviewContainer.setAttribute('data-id', 'question-toreview');
    toReviewContainer.style.marginLeft = '10px';
    toReviewContainer.style.display = 'none';
    container.appendChild(toReviewContainer);

    // For a spacing between icons and the menu glyp
    const emptyContainer = document.createElement('div');
    emptyContainer.style.marginLeft = '10px';
    container.appendChild(emptyContainer);


    container.appendChild(burgerButton);
    container.appendChild(menu);
    return container;
}


// ---------------------------------------------------------
// Creation of the question menu options
// ---------------------------------------------------------
function createQuestionOptionsMenuEditor(questionData) {

    var menuWidth = '100px';

    // Creation of the dropdown menu (hidden by default)
    const menu = document.createElement('div');
    menu.classList.add('menu-container-right');
    menu.style.display = 'none';
    menu.style.top = 'calc(100% + 4px)'; // Right below the button
    menu.style.width = menuWidth;


    // --------------------------------------------------------
    // Flag
    const flagContainer = document.createElement('div');
    flagContainer.setAttribute('data-id', 'question-menu-flag');
    flagContainer.classList.add('menu');
    flagContainer.classList.add('menu-question');
    flagContainer.classList.add('menu-content-left');
    flagContainer.addEventListener('click', () => toggleQuestionFlagEditor(questionData));
    menu.appendChild(flagContainer);

    const flatIcon = document.createElement('img');
    flatIcon.style.marginLeft = '2px';
    flatIcon.src = '../images/icons8/id-OlqAOgQMTa9r-size-16-color-ffffff-d78c7c27.png';
    flagContainer.appendChild(flatIcon);

    const flagOption = document.createElement('div');
    flagOption.style.marginLeft = '2px';
    flagOption.innerText = translations['filterFlag'][lang];
    flagContainer.appendChild(flagOption);


    // --------------------------------------------------------
    // Mute
    const muteContainer = document.createElement('div');
    muteContainer.setAttribute('data-id', 'question-menu-mute');
    muteContainer.classList.add('menu');
    muteContainer.classList.add('menu-question');
    muteContainer.classList.add('menu-content-left');
    muteContainer.addEventListener('click', () => toggleQuestionMute(questionData));
    menu.appendChild(muteContainer);

    const muteIcon = document.createElement('img');
    muteIcon.style.marginLeft = '2px';
    muteIcon.src = '../images/icons8/id-9407-size-16-color-ffffff-a933213a.png';
    muteContainer.appendChild(muteIcon);

    const menuOption = document.createElement('div');
    menuOption.style.marginLeft = '2px';
    menuOption.innerText = translationse['mute'][lang];
    muteContainer.appendChild(menuOption);


    // --------------------------------------------------------
    // To be reviewed
    const toReviewContainer = document.createElement('div');
    toReviewContainer.setAttribute('data-id', 'question-menu-toreview');
    toReviewContainer.classList.add('menu');
    toReviewContainer.classList.add('menu-question');
    toReviewContainer.classList.add('menu-content-left');
    toReviewContainer.addEventListener('click', () => toggleQuestionToReview(questionData));
    menu.appendChild(toReviewContainer);

    const toReviewIcon = document.createElement('img');
    toReviewIcon.style.marginLeft = '2px';
    toReviewIcon.src = '../images/icons8/id-78997-size-18-color-ffffff-2b52a59a.png';
    toReviewContainer.appendChild(toReviewIcon);

    const toReviewOption = document.createElement('div');
    toReviewOption.style.marginLeft = '2px';
    toReviewOption.innerText = translationse['toReview'][lang];
    toReviewContainer.appendChild(toReviewOption);


    // --------------------------------------------------------
    // Delete
    const deleteContainer = document.createElement('div');
    deleteContainer.setAttribute('data-id', 'question-menu-delete');
    deleteContainer.classList.add('menu');
    deleteContainer.classList.add('menu-question');
    deleteContainer.classList.add('menu-content-left');
    deleteContainer.addEventListener('click', () => deleteQuestion(questionData));
    menu.appendChild(deleteContainer);

    const deleteIcon = document.createElement('img');
    deleteIcon.src = '../images/icons8/id-63688-size-20-color-ff0000-3a9dce16.png';
    deleteContainer.appendChild(deleteIcon);

    const deleteOption = document.createElement('div');
    deleteOption.innerText = translationse['delete'][lang];
    deleteContainer.appendChild(deleteOption);

    return menu;
}


// --------------------------------------------------------------------------
// Delete the question given in parameter
// --------------------------------------------------------------------------
function deleteQuestion(questionData) {

    decrementQuestionKindCount(questionData.questionKind);

    const formNo = document.getElementById('examFormNo');
    formNo.removeChild(questionData.questionIndexParent);

    const formQuestion = document.getElementById('examFormQuestions');
    formQuestion.removeChild(questionData.questionWrapper);

    data.questions = data.questions.filter(q => q != questionData);


    data.questions.forEach((question, questionIndex) => {
        question.questionIndexNoDiv.innerText = questionIndex + 1;
        question.questionNumDiv.innerText = `${questionIndex + 1}.`;
    });

    updateFilterPanel();
    updateStateBarAlerts();
    markEditorModified();
    reportExamCompliance();

    console.log(`Question deleted; ${questionData.index}`);
}


// --------------------------------------------------------------------------
// If the question-review indicator is displayed, hides it. 
// Otherwise, displays it.
// --------------------------------------------------------------------------
function toggleQuestionToReview(questionData) {

    if (questionData.toReview)
        hideToReviewQuestion(questionData);
    else
        showToReviewQuestion(questionData);

    console.log(`To-Review option clicked; question ${questionData.index}, state: ${questionData.toReview}`);
}


// --------------------------------------------------------------------------
// Narks que question-data to be reviewed by AI
// --------------------------------------------------------------------------
function markQuestionToReview(questionData) {

    if (questionData.toReview == false) {
        showToReviewQuestion(questionData);
    }
}


// --------------------------------------------------------------------------
// Turns the to-review icon to visible
// --------------------------------------------------------------------------
function showToReviewQuestion(questionData) {

    const menu = questionData.questionWrapper.querySelector('[data-id="question-menu-toreview"]');
    menu.setAttribute('data-activated', true);

    const toReviewDiv = questionData.questionWrapper.querySelector('[data-id="question-toreview"]');

    const img = document.createElement('img');
    img.src = '../images/icons8/id-78997-size-22-color-D87700-86332648.png';
    img.addEventListener('click', () => hideToReviewQuestion(questionData));
    img.style.cursor = 'pointer';

    toReviewDiv.appendChild(img);
    toReviewDiv.style.display = null;
    g_elements.toReviewAlert.style.display = 'block';
    questionData.toReview = true;
    updateQuestionPolicyCompliance(questionData);

    markEditorModified();
}


// --------------------------------------------------------------------------
// Turns the to-review icon to hidden
// --------------------------------------------------------------------------
function hideToReviewQuestion(questionData) {

    const menu = questionData.questionWrapper.querySelector('[data-id="question-menu-toreview"]');
    menu.setAttribute('data-activated', false);

    const toReviewDiv = questionData.questionWrapper.querySelector('[data-id="question-toreview"]');
    toReviewDiv.innerText = '';
    toReviewDiv.style.display = 'none';
    questionData.toReview = false;
    updateQuestionPolicyCompliance(questionData);

    markEditorModified();

    if (!data.questions.some(q => q.toReview)) {
        g_elements.toReviewAlert.style.display = 'none';
    }
}


// --------------------------------------------------------------------------
// If the question-flag is displayed, hides it. Otherwise, displays it.
// --------------------------------------------------------------------------
function toggleQuestionMute(questionData) {

    if (questionData.muted)
        hideMutedQuestion(questionData);
    else
        showMutedQuestion(questionData);

    console.log(`Muted option clicked; question ${questionData.index}, state: ${questionData.muted}`);
}


// --------------------------------------------------------------------------
// Turns the muted-icon to visible
// --------------------------------------------------------------------------
function showMutedQuestion(questionData) {

    const menu = questionData.questionWrapper.querySelector('[data-id="question-menu-mute"]');
    menu.setAttribute('data-activated', true);

    const muteDiv = questionData.questionWrapper.querySelector('[data-id="question-mute"]');

    const img = document.createElement('img');
    img.src = '../images/icons8/id-9407-size-22-color-D87700-083c5645.png';
    img.addEventListener('click', () => hideMutedQuestion(questionData));
    img.style.cursor = 'pointer';

    muteDiv.appendChild(img);
    muteDiv.style.display = null;

    questionData.muted = true;
    updateQuestionPolicyCompliance(questionData);

    markEditorModified();
}


// --------------------------------------------------------------------------
// Turns the muted-icon to hidden
// --------------------------------------------------------------------------
function hideMutedQuestion(questionData) {

    const menu = questionData.questionWrapper.querySelector('[data-id="question-menu-mute"]');
    menu.setAttribute('data-activated', false);

    const muteDiv = questionData.questionWrapper.querySelector('[data-id="question-mute"]');
    muteDiv.innerText = '';
    muteDiv.style.display = 'none';

    questionData.muted = false;
    updateQuestionPolicyCompliance(questionData);

    markEditorModified();
}


// --------------------------------------------------------------------------
// If the question-flag is displayed, hides it. Otherwise, displays it.
// --------------------------------------------------------------------------
function toggleMenuFilters(e) {

    if (data == null) return;

    e.stopPropagation();

    const menu = document.getElementById('menu-filters');
    const isVisible = getComputedStyle(menu).display !== 'none';

    hideMenusEditor();

    menu.style.display = isVisible ? 'none' : 'block';

    if (!isVisible) {
        const buttonRect = e.currentTarget.getBoundingClientRect();
        const menuWidth = Math.max(menu.offsetWidth, 178);
        const left = Math.min(buttonRect.left, window.innerWidth - menuWidth - 8);

        menu.style.position = 'fixed';
        menu.style.left = `${Math.max(8, left)}px`;
        menu.style.top = `${buttonRect.bottom + 4}px`;
        menu.style.zIndex = '10020';
    }
}


// ---------------------------------------------------------
// Create a 'burger button' type button
// ---------------------------------------------------------
function createBurgerButtonEditor() {

    const btn = document.createElement('button');
    btn.style.background = 'transparent';
    btn.style.border = 'none';
    btn.style.cursor = 'pointer';
    btn.style.display = 'flex';
    btn.style.flexDirection = 'column';
    btn.style.justifyContent = 'space-around';
    btn.style.alignItems = 'center';
    btn.style.width = '24px';
    btn.style.height = '24px';
    btn.style.padding = '0';

    // Three 'lines' of the burger
    const line1 = document.createElement('span');
    const line2 = document.createElement('span');
    const line3 = document.createElement('span');

    [line1, line2, line3].forEach(line => {
        line.style.display = 'block';
        line.style.width = '20px';
        line.style.height = '2px';
        line.style.backgroundColor = '#333';
        line.style.margin = '2px 0'; // Small vertical spacing
    });

    btn.appendChild(line1);
    btn.appendChild(line2);
    btn.appendChild(line3);

    return btn;
}


// --------------------------------------------------------------------------
// Turns the flag to visible
// --------------------------------------------------------------------------
function showQuestionFlagEditor(questionData) {

    const menu = questionData.questionWrapper.querySelector('[data-id="question-menu-flag"]')
    menu.setAttribute('data-activated', true);

    const flagDiv = questionData.questionWrapper.querySelector('[data-id="question-flag"]');

    const img = document.createElement('img');
    img.src = '../images/icons8/id-OlqAOgQMTa9r-size-20-color-D87700-b12a6d94.png';
    img.addEventListener('click', (e) => hideQuestionFlagEditor(questionData));
    img.style.cursor = 'pointer';

    flagDiv.appendChild(img);
    flagDiv.style.display = '';

    questionData.flagged = true;
    questionData.questionWrapper.setAttribute('data-user-flag', 'yes');

    markEditorModified();
}


// --------------------------------------------------------------------------
// Turns the flag to hidden
// --------------------------------------------------------------------------
function hideQuestionFlagEditor(questionData) {

    const menu = questionData.questionWrapper.querySelector('[data-id="question-menu-flag"]')
    menu.setAttribute('data-activated', false);

    const flagDiv = questionData.questionWrapper.querySelector('[data-id="question-flag"]');
    flagDiv.innerText = '';
    flagDiv.style.display = 'none';

    questionData.flagged = false;
    questionData.questionWrapper.setAttribute('data-user-flag', 'no');

    markEditorModified();
}


// ---------------------------------------------------------
// Hides the question-menu
// ---------------------------------------------------------
function hideMenusEditor() {

    menus = document.querySelectorAll('.menu-container-right');

    menus.forEach((m) => {
        if (m.style.display === 'block')
            m.style.display = 'none';
    });

    menus = document.querySelectorAll('.menu-container-left');

    menus.forEach((m) => {
        if (m.style.display === 'block')
            m.style.display = 'none';
    });
}


// --------------------------------------------------------------------------
// If the question-flag is displayed, hides it. Otherwise, displays it.
// --------------------------------------------------------------------------
function toggleQuestionFlagEditor(questionData) {

    let state = questionData.questionWrapper.getAttribute('data-user-flag');

    if (state !== 'yes')
        showQuestionFlagEditor(questionData);
    else
        hideQuestionFlagEditor(questionData);

    console.log(`Flag option clicked; question ${questionData.index}`);
}


// --------------------------------------------------------------------------
// If the links list is displayed, hides it. Otherwise, displays it.
// --------------------------------------------------------------------------
function toggleMenuLinks(e) {

    if (data == null) return;

    e.stopPropagation();

    const menu = document.getElementById('menu-links');
    let display = menu.style.display;

    hideMenusEditor();

    menu.style.display = (display === 'none' ? 'block' : 'none');
    menu.style.top = 'calc(100% + 4px)';
}
