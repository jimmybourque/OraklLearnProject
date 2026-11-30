var currentContentSection = null;
var currentContentChapter = null;


// ---------------------------------------------------------------------------------------
// Display the editor for the list of information related to the selected chapter.
// ---------------------------------------------------------------------------------------
function editRelatedContentsChapter(sectionIndex, chapterIndex) {

    isBookEditing = null;

    currentContentSection = bookStructure.sections[sectionIndex];
    currentContentChapter = currentContentSection.chapters[chapterIndex];

    isRelContentEditorView = 'yes';

    showRelatedContentsList();
    document.getElementById('popupRelatedContents').style.display = 'flex';
}


// ---------------------------------------------------------------------------------------
// The user has confirmed the information.
// ---------------------------------------------------------------------------------------
function closeRelatedContentEditor() {

    isBookEditing = null;
    currentBurgerButton = null;
    currentBurgerMenu = null;
    isRelContentEditorView = null;

    renderBookStructureEditor();

    document.getElementById('popupRelatedContents').style.display = 'none';
}


// ---------------------------------------------------------------------------------------
// Display the remaining character count for entering the book's topic.
// ---------------------------------------------------------------------------------------
function updateRelatedContentRemainingCounter() {

    const textArea = document.getElementById('txtRelatedContent');
    const remainingChars = document.getElementById('remainingRelativeContentChars');
    const maxLength = textArea.getAttribute('Maxlength');
    const currentLength = textArea.value.length;

    remainingChars.textContent = `${currentLength}/${maxLength}`;
}


// ---------------------------------------------------------------------------------------
// Display the list of information related to the chapter.
// ---------------------------------------------------------------------------------------
function showRelatedContentsList() {

    const container = document.getElementById('relatedContentView');
    container.innerHTML = '';
    setUserInputsView(container, 'viewRelatedContentOptions');


    // Chapter title
    const title = document.createElement('div');
    title.innerText = `${translationsbd['chapter'][lang]}: ${currentContentChapter.title}`;
    title.style.fontSize = '14px';
    title.style.paddingBottom = '15px';
    title.style.color = 'black';
    container.appendChild(title);


    // List
    const ul = document.createElement('ul');
    ul.classList.add('book-structure');
    ul.style.borderRadius = '5px';
    ul.style.paddingTop = '5px';
    ul.style.paddingBottom = '5px';
    ul.style.backgroundColor = 'white';

    currentContentChapter.relatedContents.forEach((contentItem, contentIndex) => {

        const liContent = document.createElement('li');
        liContent.classList.add('book-structure');
        liContent.dataset.index = contentIndex;

        const contentWrapper = document.createElement('div');
        contentWrapper.classList.add('struct-editor-input-wrapper');

        const contentIcon = document.createElement('img');
        contentIcon.classList.add('struct-editor-icon-chapter');
        contentIcon.src = '../images/icons8/id-gouCEG68mCdY-size-24-color-000000-a714fe6e.png'


        // Display the content in text and editing mode.
        const contentDisplaySpan = document.createElement('div');
        contentDisplaySpan.textContent = contentItem;
        contentDisplaySpan.style.fontWeight = 'normal';
        contentDisplaySpan.style.paddingRight = '40px';
        contentDisplaySpan.style.fontSize = '14px';
        contentDisplaySpan.classList.add('struct-editor-span-section-title');
        contentDisplaySpan.id = `relatedContent-display-${contentIndex}`;


        const inputContainer = document.createElement('div');
        inputContainer.classList.add('relatedcontents-textarea-container');
        inputContainer.id = `relatedContent-editor-content-${contentIndex}`;

        let maxLen = profile.modelPolicies.book.synopsys.length.maximum;

        const contentTextInput = document.createElement('textarea');
        contentTextInput.classList.add('title');
        contentTextInput.classList.add('relatedcontents-textarea-edit');
        contentTextInput.value = contentItem;
        contentTextInput.maxLength = maxLen;
        contentTextInput.id = `relatedContent-editor-content-input-${contentIndex}`;
        inputContainer.appendChild(contentTextInput);

        const error = document.createElement('div');
        error.id = `${contentTextInput.id}-error`;
        error.classList.add('error-input-message');
        error.style.marginBottom = '4px';
        error.style.marginTop = '-4px';
        error.style.maxLength = maxLen;
        inputContainer.appendChild(error);

        appendRemainingChars(inputContainer, maxLen, contentTextInput);


        // Add the elements to the wrapper
        contentWrapper.appendChild(contentIcon);
        contentWrapper.appendChild(contentDisplaySpan);
        contentWrapper.appendChild(inputContainer);


        const opEdit = () => toggleEditContent(contentIndex);
        const opDelete = () => deleteContent(contentIndex);
        const opSave = () => saveContent(contentIndex);
        const opCancel = () => cancelEditContent(contentIndex);
        const goLevelUp = () => levelUpContent(contentIndex);

        createRelatedContentMenu(contentIndex, contentWrapper, opEdit, opDelete, goLevelUp, opSave, opCancel);

        liContent.appendChild(contentWrapper);

        ul.appendChild(liContent);
    });

    container.appendChild(ul);

    // Error message
    const error = document.createElement('div');
    error.id = 'related-content-error';
    error.classList.add('errorLabel');
    container.appendChild(error);

    // Buttons
    const buttonContainer = document.createElement('div');
    buttonContainer.style.display = 'flex';
    buttonContainer.style.flexDirection = 'row';
    buttonContainer.style.marginTop = '15px';
    buttonContainer.style.gap = '20px';

    const addContentButton = createStructureButton('content', null, 'add-related-content', 'addRelatedContent');
    buttonContainer.appendChild(addContentButton);

    const exitContentButton = createStructureButton('contentexit', null, 'exit-related-content', 'closeButton');
    buttonContainer.appendChild(exitContentButton);



    // Relation content count policy
    const rError = document.createElement('div');
    rError.id = 'related-content-count-error';
    rError.classList.add('error-input-message');
    rError.style.marginTop = '5px';
    rError.style.marginLeft = '0px';
    rError.style.marginRight = '0px';
    rError.style.marginBottom = '20px';
    container.appendChild(rError);

    validRelatedContentPolicies(container);

    container.appendChild(buttonContainer);
}


function showContentEditor(contentIndex) {

    const display = document.getElementById(`relatedContent-display-${contentIndex}`);
    display.style.display = 'none';

    structureEditing = true;

    const container = document.getElementById(`relatedContent-editor-content-${contentIndex}`);
    container.style.display = 'inline-block';

    const input = document.getElementById(`relatedContent-editor-content-input-${contentIndex}`);
    input.setSelectionRange(0, 0);
    input.focus();
}


// ---------------------------------------------------------------------------------------
// Enable edit mode; the view, effects, etc.
// ---------------------------------------------------------------------------------------
function toggleEditContent(contentIndex) {

    if (isBookEditing != null) return;
    isBookEditing = 'edit';

    showContentEditor(contentIndex);

    var evt = function (event) {
        if (event.key === 'Enter') {
            saveContent(contentIndex);
        } else if (event.key === 'Escape') {
            cancelEditContent(contentIndex);
        }
    };

    // Intercept ESCAPE and ENTER
    const input = document.getElementById(`relatedContent-editor-content-${contentIndex}`);
    input.addEventListener('keydown', evt);
}


// ---------------------------------------------------------------------------------------
// Display an error message to the user  
// ---------------------------------------------------------------------------------------
let addContentResetId = null;
function relatedContentError(textId) {

    const error = document.getElementById('related-content-error');
    error.innerText = translationsbd['maximumRelatedContent'][lang];

    if (addContentResetId != null) {
        clearInterval(addContentResetId);
    }

    const reset = () => {
        clearInterval(addContentResetId);
        addContentResetId = null

        error.innerText = '';
    }

    addContentResetId = setInterval(reset, 5000);
}


// ---------------------------------------------------------------------------------------
// Function to add new related information
// ---------------------------------------------------------------------------------------
function addContent() {

    // Related content count policy
    let cmax = profile.modelPolicies.book.synopsys.count.maximum;
    if (currentContentChapter.relatedContents.length >= cmax) {

        const error = document.getElementById('related-content-count-error');
        error.style.display = 'block';
        error.innerText = translations['relatedContentMaxCountViolation'][lang].replace('{max}', cmax);

        return;
    }


    if (currentContentChapter.relatedContents.length >= profile.modelPolicies.book.synopsys.count.maximum) {

        relatedContentError('maximumRelatedContent');
        return;
    }

    const content = "";

    currentContentChapter.relatedContents.push(content);
    showRelatedContentsList();

    var contentIndex = currentContentChapter.relatedContents.length - 1;
    isBookEditing = 'add';


    currentBurgerButton = document.getElementById(`related-content-burger-menu-${contentIndex}`);
    currentBurgerMenu = document.getElementById(`content-menu-edit-${contentIndex}`);

    document.querySelectorAll('.burger-button')
        .forEach(btn => btn.style.display = (btn != currentBurgerButton) ? 'none' : false);

    document.querySelectorAll('.add-structure-button').forEach(btn => btn.disabled = true);

    showContentEditor(contentIndex);


    // Intercept ESCAPE and ENTER
    var evt = function (event) {
        if (event.key === 'Enter') {
            saveContent(contentIndex);
        } else if (event.key === 'Escape') {
            cancelEditContent(contentIndex);
        }
    };

    // Interception ESCAPE et ENTER
    const input = document.getElementById(`relatedContent-editor-content-input-${contentIndex}`);
    input.addEventListener('keydown', evt);
}


// ---------------------------------------------------------------------------------------
// Save the new information or the existing information.
// ---------------------------------------------------------------------------------------
function saveContent(contentIndex) {

    const input = document.getElementById(`relatedContent-editor-content-input-${contentIndex}`);
    const error = document.getElementById(`${input.id}-error`);
    const display = document.getElementById(`relatedContent-display-${contentIndex}`);

    let min = profile.modelPolicies.book.synopsys.length.minimum;

    if (input.value.trim() === "" || input.value.trim().length < min) {

        error.innerText = translationsbd['contentMinLength'][lang].replace('{min}', min);
        error.style.display = 'block';
        return;
    }

    currentContentChapter.relatedContents[contentIndex] = input.value;
    display.textContent = input.value; // Update the label with the new text
    isBookEditing = null;

    showRelatedContentsList();
}


// ---------------------------------------------------------------------------------------
// Delete the information row
// ---------------------------------------------------------------------------------------
function deleteContent(contentIndex) {

    // Related content count policy
    let cmin = profile.modelPolicies.book.synopsys.count.minimum;
    if (currentContentChapter.relatedContents.length <= cmin) {

        const error = document.getElementById('related-content-count-error');
        error.style.display = 'block';
        error.innerText = translations['relatedContentMinCountViolation'][lang].replace('{min}', cmin);

        return;
    }


    currentContentChapter.relatedContents.splice(contentIndex, 1);
    showRelatedContentsList();
}


// ---------------------------------------------------------------------------------------
// Cancel the new information or the edit made to the existing row
// ---------------------------------------------------------------------------------------
function cancelEditContent(contentIndex) {

    if (isBookEditing === 'add') {
        currentContentChapter.relatedContents.splice(contentIndex, 1); // Delete the text if it's an addition
    }

    isBookEditing = null;
    showRelatedContentsList();
}

// ---------------------------------------------------------------------------------------
// Create a new chapter with the text of the related information
// ---------------------------------------------------------------------------------------
function levelUpContent(contentIndex) {

    // Add the chapter
    const newChapter = {
        title: currentContentChapter.relatedContents[contentIndex],
        relatedContents: []
    };

    currentContentSection.chapters.push(newChapter);

    // Remove the information from the list of related information
    currentContentChapter.relatedContents.splice(contentIndex, 1);
    closeRelatedContentEditor();
}


// ----------------------------------------------
// Validates the related content count policies.
// ----------------------------------------------
function validRelatedContentPolicies(container) {

    let min = profile.modelPolicies.book.synopsys.count.minimum;
    let max = profile.modelPolicies.book.synopsys.count.maximum;

    const error = container.querySelector('[id="related-content-count-error"]');

    if (currentContentChapter.relatedContents.length < min) {

        error.innerText = translations['relatedContentMinCountViolation'][lang].replace('{min}', min);
        error.style.display = 'block';

    } else if (currentContentChapter.relatedContents.length > max) {

        error.innerText = translations['relatedContentMaxCountViolation'][lang].replace('{max}', max);
        error.style.display = 'block';

    } else {
        error.style.display = 'none';
    }
}