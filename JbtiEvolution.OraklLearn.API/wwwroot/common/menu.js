// ----------------------------------------------------------
// Handles the review filter menu interaction, applies the 
// selected filter mode, updates the UI, and logs the 
// active mode.
// ----------------------------------------------------------
function menuFilterReviewExam(mode) {

    console.log('menuFilterReviewExam fired');

    const menu = document.getElementById('menu-filters');
    menu.style.display = 'none';

    let activeMode = filterReviewViewer(mode);

    const menuFilterFlagged = document.getElementById('menuFilterFlagged');
    const menuFilterCorrect = document.getElementById('menuFilterCorrect');
    const menuFilterIncorrect = document.getElementById('menuFilterIncorrect');
    const menuFilterToReview = document.getElementById('menuFilterToReview');
    const btnFilters = document.getElementById('btn-filters');

    menuFilterFlagged.setAttribute('data-activated', false);
    menuFilterToReview.setAttribute('data-activated', false);
    menuFilterCorrect.setAttribute('data-activated', false);
    menuFilterIncorrect.setAttribute('data-activated', false);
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
    } else if (activeMode == 'toreview') {
        btnFilters.setAttribute('data-activated', true);
        menuFilterToReview.setAttribute('data-activated', true);
    }

    console.log(`Filtering mode: ${activeMode}`);
}


// ---------------------------------------------------------
// Creation of the burger button and its options menu
// ---------------------------------------------------------
function createExamMenuQuestions(wrapper) {

    // Relative container (to position the menu absolutely)
    const container = document.createElement('div');
    container.style.position = 'relative';
    container.style.display = 'flex';
    container.style.marginLeft = 'auto';	// Push the container to the right

    const menu = createQuestionOptionsMenuExam(wrapper);
    const burgerButton = createBurgerButtonExam();

    // Toggle the menu on click of the burger button
    burgerButton.addEventListener('click', (e) => {
        e.stopPropagation();

        hideMenusExam();
        menu.style.display = (menu.style.display === 'none' ? 'block' : 'none');
    });

    // Close the menu if clicked elsewhere in the wrapper
    wrapper.addEventListener('click', () => hideMenusExam());

    // Flag container
    const flagContainer = document.createElement('flagContainer');
    flagContainer.id = `question-flag`;
    flagContainer.style.marginRight = '10px';
    flagContainer.style.marginLeft = '10px';
    flagContainer.style.minHeight = '20px';
    flagContainer.style.minWidth = '20px';
    container.appendChild(flagContainer);


    container.appendChild(burgerButton);
    container.appendChild(menu);
    return container;
}


// ---------------------------------------------------------
// Creation of the question menu options
// ---------------------------------------------------------
function createQuestionOptionsMenuExam(wrapper) {

    var menuWidth = '100px';

    // Creation of the dropdown menu (hidden by default)
    const menu = document.createElement('div');
    menu.classList.add('menu-container-right');
    menu.style.display = 'none';
    menu.style.top = 'calc(100% + 4px)'; // Right below the button
    menu.style.width = menuWidth;

    // -- "Flag" option --
    const flagOption = document.createElement('div');
    flagOption.id = `question-menu-flag`;
    flagOption.classList.add('menu');
    flagOption.innerText = translations['filterFlag'][lang];
    flagOption.addEventListener('click', (e) => toggleQuestionFlagExam(wrapper));

    menu.appendChild(flagOption);
    return menu;
}


// --------------------------------------------------------------------------
// If the question-flag is displayed, hides it. Otherwise, displays it.
// --------------------------------------------------------------------------
function toggleMenuFiltersExam(e) {

    e.stopPropagation();

    const menu = document.getElementById('menu-filters');
    let display = menu.style.display;

    hideMenusExam();

    menu.style.display = (display === 'none' ? 'block' : 'none');
    menu.style.top = 'calc(100% + 4px)';
}


// ---------------------------------------------------------
// Create a 'burger button' type button
// ---------------------------------------------------------
function createBurgerButtonExam() {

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
function showQuestionFlagExam(wrapper, index) {

    const menu = wrapper.querySelector('[id="question-menu-flag"]');
    menu.setAttribute('data-activated', true);

    const flagDiv = wrapper.querySelector('[id="question-flag"]');

    const img = document.createElement('img');
    img.src = '../images/icons8/id-2755-size-20-color-D87700-1034b2bb.png';
    img.addEventListener('click', (e) => hideQuestionFlagExam(wrapper, index));
    img.style.cursor = 'pointer';

    flagDiv.appendChild(img);
    flagDiv.style.display = '';

    wrapper.setAttribute('data-user-flag', 'yes');
}


// --------------------------------------------------------------------------
// Turns the flag to hidden
// --------------------------------------------------------------------------
function hideQuestionFlagExam(wrapper, index) {

    const menu = wrapper.querySelector('[id="question-menu-flag"]');
    menu.setAttribute('data-activated', false);

    const flagDiv = wrapper.querySelector('[id="question-flag"]');
    flagDiv.innerText = '';
    flagDiv.style.display = 'none';

    wrapper.setAttribute('data-user-flag', 'no');
}


// ----------------------------------------------------------
// Hide the top menu
// ----------------------------------------------------------
function menuReleaseFilter() {

    console.log('menuReleaseFilter fired')
    menuFilterReviewExam(null);
}


// ---------------------------------------------------------
// Hides the question-menu
// ---------------------------------------------------------
function hideMenusExam() {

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
function toggleQuestionFlagExam(wrapper, index) {

    let state = wrapper.getAttribute('data-user-flag');

    if (state !== 'yes')
        showQuestionFlagExam(wrapper, index);
    else
        hideQuestionFlagExam(wrapper, index);

    console.log(`Flag option clicked; question ${index}`);
}