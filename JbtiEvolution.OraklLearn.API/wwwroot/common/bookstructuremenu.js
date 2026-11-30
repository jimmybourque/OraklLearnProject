var isBookEditing = null;  // To manage the global edit state
var currentBurgerButton = null;
var currentBurgerMenu = null;
var localBookStructure = null;
var localBookStructureRelContEnabled = null; // If related content is supported
var localOnSelectEvent = null;
var localAppendHeader = null;
var localQuizEnabled = null;
var isRelContentEditorView = null;


// Book structure (summary, sections and chapters)
const bookSectionIndex_Cover = 'book-cover';
const bookSectionIndex_Chapter = 'chapter-content';
const bookChapterIndex_Quiz = 'section-quiz';


// ---------------------------------------------------------
// Creation of the section and chapter menus
// ---------------------------------------------------------
function createStructureMenu(sectionIndex, chapterIndex, wrapper,
    opEdit, opDelete, opEditContents, opSave, opCancel) {

    const burgerButton = createBurgerButton();
    burgerButton.style.zIndex = '1001';


    // Relative container (to position the menu absolutely)
    const container = document.createElement('div');
    container.style.position = 'absolute';
    container.style.display = 'flex';
    container.style.alignSelf = 'flex-start';
    container.style.top = 11;
    container.style.right = 0;
    container.style.marginLeft = 'auto'; // Push the container to the right
    container.style.alignSelf = 'center';


    // Creation of the dropdown menu when the read-only mode is activated (hidden by default)

    const readModeMenu = createStructureContextMenu('structure-menu', 'read', sectionIndex, chapterIndex);

    if (opEdit != null) {
        appendMenu(burgerButton, readModeMenu, 'editMenu', opEdit, true);
        appendMenuLine(readModeMenu);
    }

    if (opEditContents && (localBookStructureRelContEnabled == true))
        appendMenu(burgerButton, readModeMenu, 'contentMenu', opEditContents);

    if (opDelete != null) {
        appendMenu(burgerButton, readModeMenu, 'deleteMenu', opDelete, false);
    }


    // Creation of the dropdown menu when the editing mode is activated (hidden by default)
    const editingModeMenu = createStructureContextMenu('structure-menu', 'edit', sectionIndex, chapterIndex);
    editingModeMenu.style.marginTop = '2px';
    appendMenu(burgerButton, editingModeMenu, 'saveMenu', opSave, false);
    appendMenu(burgerButton, editingModeMenu, 'cancelMenu', opCancel, false);


    let chapter = chapterIndex != null ? '-' + chapterIndex : '';
    burgerButton.id = `structure-burger-menu-${sectionIndex}${chapter}`;


    // Toggle the menu on click of the burger button
    burgerButton.addEventListener('click', (e) => {

        e.stopPropagation();

        if (isBookEditing != null && currentBurgerButton != burgerButton)
            return;

        setStructMenuStates(burgerButton);


        editingModeMenu.style.display = isBookEditing != null ? (editingModeMenu.style.display == 'none' ? 'block' : 'none') : 'none';
        readModeMenu.style.display = isBookEditing == null ? (readModeMenu.style.display == 'none' ? 'block' : 'none') : 'none';

        if (editingModeMenu.style.display == 'block' || readModeMenu.style.display == 'block') {

            currentBurgerButton = burgerButton;

            if (editingModeMenu.style.display == 'block')
                currentBurgerMenu = editingModeMenu;
            else
                currentBurgerMenu = readModeMenu;

        } else {

            burgerButton.style.backgroundColor = null;
            editingModeMenu.style.display = 'none';
            readModeMenu.style.display = 'none';
        }
    });

    container.appendChild(burgerButton);
    container.appendChild(readModeMenu);
    container.appendChild(editingModeMenu);

    wrapper.appendChild(container);
}


// ---------------------------------------------------------
// Create a 'burger button' type button
// ---------------------------------------------------------
function createBurgerButton() {

    const btn = document.createElement('div');
    btn.classList.add('burger-button');
    btn.style.cursor = 'pointer';
    btn.style.width = '24px';
    btn.style.height = '24px';
    btn.style.marginLeft = '5px';

    return btn;
}


// ---------------------------------------------------------
// Create the visible element for a menu option.
// ---------------------------------------------------------
function createStructureContextMenu(prefix, mode, firstIndex, secondIndex) {

    let second = secondIndex != null ? '-' + secondIndex : '';

    const menu = document.createElement('div');
    menu.id = `${prefix}-${mode}-${firstIndex}${second}`;
    menu.classList.add('menu-container-right');
    menu.style.display = 'none';
    menu.style.top = 'calc(100% + 4px)'; // Right below the button
    menu.style.width = '100px';

    return menu;
}


// ---------------------------------------------------------
// Display the burger button only for the current row.
// Otherwise, all buttons are visible.
// ---------------------------------------------------------
function setStructMenuStates(burgerButton) {

    if (currentBurgerButton != null && currentBurgerButton != burgerButton)
        currentBurgerButton = null;

    if (currentBurgerMenu != null && currentBurgerButton != burgerButton) {

        currentBurgerMenu.style.display = 'none';
        currentBurgerMenu = null;
    }
}


// ---------------------------------------------------------
// Generic function to add a menu option to the specified menu
// ---------------------------------------------------------
function appendMenu(burgerButton, menu, labelId, operation, hide) {

    const _oper = () => {

        document.querySelectorAll('.burger-button')
            .forEach(btn => btn.style.display = (btn != burgerButton && hide) ? 'none' : false);

        document.querySelectorAll('.add-structure-button')
            .forEach(btn => btn.disabled = hide);

        operation();

        menu.style.display = 'none';
    };

    const option = document.createElement('div');
    option.classList.add('menu');
    option.innerText = translations[labelId][lang];
    option.style.marginBottom = '2px';
    option.addEventListener('click', (e) => _oper());

    menu.appendChild(option);
}


// ---------------------------------------------------------
// Generic function to add a blank line between two options
// ---------------------------------------------------------
function appendMenuLine(menu) {

    const option = document.createElement('div');
    option.classList.add('menu');
    option.style.height = '5px';
    option.style.opacity = '0.7';

    option.style.paddingTop = '0px';
    option.style.paddingBottom = '0px';

    option.style.marginBottom = '2px';
    option.style.marginLeft = '5px';
    option.style.marginRight = '5px';

    menu.appendChild(option);
}


// ---------------------------------------------------------
// Creation of the related content menu
// ---------------------------------------------------------
function createRelatedContentMenu(contentIndex, wrapper,
    opEdit, opDelete, opLevelUp, opSave, opCancel) {

    const burgerButton = createBurgerButton();
    burgerButton.style.zIndex = '1001';

    // Relative container (to position the menu absolutely)
    const container = document.createElement('div');
    container.style.position = 'absolute';
    container.style.display = 'flex';
    container.style.alignSelf = 'flex-start';
    container.style.top = 11;
    container.style.right = 0;
    container.style.marginLeft = 'auto'; // Push the container to the right
    container.style.alignSelf = 'center';


    // Creation of the dropdown menu when the read-only mode is activated (hidden by default)
    const readModeMenu = createStructureContextMenu('content-menu', 'read', contentIndex);
    appendMenu(burgerButton, readModeMenu, 'editMenu', opEdit, true);
    appendMenu(burgerButton, readModeMenu, 'levelUpMenu', opLevelUp);
    appendMenuLine(readModeMenu);
    appendMenu(burgerButton, readModeMenu, 'deleteMenu', opDelete, false);


    // Creation of the dropdown menu when the editing mode is activated (hidden by default)
    const editingModeMenu = createStructureContextMenu('content-menu', 'edit', contentIndex);
    editingModeMenu.style.marginTop = '2px';
    appendMenu(burgerButton, editingModeMenu, 'saveMenu', opSave, false);
    appendMenu(burgerButton, editingModeMenu, 'cancelMenu', opCancel, false);

    burgerButton.id = `related-content-burger-menu-${contentIndex}`;


    // Toggle the menu on click of the burger button
    burgerButton.addEventListener('click', (e) => {

        e.stopPropagation();

        if (isBookEditing != null && currentBurgerButton != burgerButton)
            return;

        setStructMenuStates(burgerButton);


        editingModeMenu.style.display = isBookEditing != null ? (editingModeMenu.style.display == 'none' ? 'block' : 'none') : 'none';
        readModeMenu.style.display = isBookEditing == null ? (readModeMenu.style.display == 'none' ? 'block' : 'none') : 'none';

        if (editingModeMenu.style.display == 'block' || readModeMenu.style.display == 'block') {

            currentBurgerButton = burgerButton;

            if (editingModeMenu.style.display == 'block')
                currentBurgerMenu = editingModeMenu;
            else
                currentBurgerMenu = readModeMenu;

        } else {

            burgerButton.style.backgroundColor = null;
            editingModeMenu.style.display = 'none';
            readModeMenu.style.display = 'none';
        }
    });

    container.appendChild(burgerButton);
    container.appendChild(readModeMenu);
    container.appendChild(editingModeMenu);

    wrapper.appendChild(container);
}