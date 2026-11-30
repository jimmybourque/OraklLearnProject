// ---------------------------------------------------------
// Create a view of the book structure editor.
// ---------------------------------------------------------
function renderBookStructure(structure, useRelatedContent, onSelectEvent = null, appendHeader = null, quizEnabled = null) {

    if (structure != null) {
        localBookStructure = structure;
        localBookStructureRelContEnabled = useRelatedContent;
        localOnSelectEvent = onSelectEvent;
        localAppendHeader = appendHeader;
        localQuizEnabled = quizEnabled;
    }

    var masterContainer = document.getElementById('book-structure-view-editor');

    if (masterContainer) {
        masterContainer.innerHTML = '';
    } else {
        masterContainer = document.createElement('div');
        masterContainer.id = 'book-structure-view-editor';
    }

    // Section count policy
    const sectionsError1 = document.createElement('div');
    sectionsError1.id = 'section-count-error-1';
    sectionsError1.classList.add('error-input-message');
    sectionsError1.style.marginBottom = '10px';
    masterContainer.appendChild(sectionsError1);


    const container = document.createElement('div');
    masterContainer.appendChild(container);


    const ul = document.createElement('ul');
    ul.classList.add('book-structure');

    if (localAppendHeader != null)
        addBookHeaderSection(ul);

    localBookStructure.sections.forEach((sectionItem, sectionIndex) => {

        var isFirstSection = sectionIndex === 0;
        var isLastSection = sectionIndex === localBookStructure.sections.length - 1;

        const liSection = document.createElement('li');
        liSection.classList.add('book-structure');
        liSection.style.border = '0.5px solid #aaa';
        liSection.dataset.index = sectionIndex;

        const sectionWrapper = document.createElement('div');
        sectionWrapper.classList.add('struct-editor-input-wrapper');
        sectionWrapper.style.marginTop = '5px';
        sectionWrapper.style.paddingBottom = '10px';

        let sectionIcon = renderSectionIcon(false, isFirstSection, isLastSection);


        // Display the title in text and edit mode with an 'Edit' button.
        const sectionDisplaySpan = document.createElement('div');
        sectionDisplaySpan.textContent = sectionItem.title;
        sectionDisplaySpan.style.fontWeight = 'bold';
        sectionDisplaySpan.classList.add('struct-editor-span-section-title');
        sectionDisplaySpan.style.fontSize = '15px';
        sectionDisplaySpan.style.marginRight = '40px';
        sectionDisplaySpan.id = `section-display-${sectionIndex}`;

        if (isFirstSection || isLastSection) {

            let chapterIndex = 0; // Only one chapter is permitted for those sections.
            let chapterItem = sectionItem.chapters[0];

            sectionDisplaySpan.style.fontSize = '14px';
            sectionDisplaySpan.style.fontWeight = 'normal';

            if (localOnSelectEvent != null) {
                sectionDisplaySpan.classList.add('selectable');
                sectionDisplaySpan.style.cursor = 'pointer';
                sectionDisplaySpan.addEventListener('click', (event) => {

                    event.stopPropagation();

                    if (localOnSelectEvent != null) {
                        g_elements.modificationStateLocked = true;
                        localOnSelectEvent(sectionIndex, chapterIndex, chapterItem.index);
                        g_elements.modificationStateLocked = false;

                        toggleLeftMainMenu();
                    }
                });
            }
        }

        if (!isFirstSection && !isLastSection) {

            const inputContainer = document.createElement('div');
            inputContainer.classList.add('structure-textarea-container');
            inputContainer.id = `struct-editor-section-${sectionIndex}`;

            let maxLen = profile.modelPolicies.book.sections.titleLength.maximum;

            const sectionTextInput = document.createElement('textarea');
            sectionTextInput.classList.add('structure-textarea-edit');
            sectionTextInput.value = sectionItem.title;
            sectionTextInput.maxLength = maxLen;
            sectionTextInput.id = `struct-editor-section-input-${sectionIndex}`;
            inputContainer.appendChild(sectionTextInput);

            const error = document.createElement('div');
            error.id = `${sectionTextInput.id}-error`;
            error.classList.add('error-input-message');
            error.style.marginBottom = '4px';
            error.style.marginTop = '-4px';
            error.style.maxLength = maxLen;
            inputContainer.appendChild(error);

            appendRemainingChars(inputContainer, maxLen, sectionTextInput);

            const buttonRow = document.createElement('div');
            buttonRow.style.display = 'flex';
            buttonRow.style.flexDirection = 'row';
            buttonRow.style.gap = '20px';
            buttonRow.setAttribute('scope', 'struct-editor-treeview');


            // Add the elements to the wrapper
            sectionWrapper.appendChild(sectionDisplaySpan);
            sectionWrapper.appendChild(inputContainer);

            const opEditSection = () => toggleEditSection(sectionIndex);
            const opDeleteSection = () => deleteSection(sectionIndex);
            const opSaveSection = () => saveSection(sectionIndex);
            const opCancelSection = () => cancelEditSection(sectionIndex);

            createStructureMenu(sectionIndex, null, sectionWrapper, opEditSection, opDeleteSection, null, opSaveSection, opCancelSection);
            liSection.appendChild(sectionWrapper);

            const ulSub = document.createElement('ul');
            ulSub.classList.add('book-structure');

            sectionItem.chapters.forEach((chapterItem, chapterIndex) => {
                renderBookChapter(ulSub, sectionIndex, chapterItem, chapterIndex);
            });

            liSection.appendChild(ulSub);
            liSection.insertAdjacentElement('beforeend', buttonRow);

            // Chapter count policy
            const chaptersError = document.createElement('div');
            chaptersError.id = `chapter-count-s${sectionIndex}-error`;
            chaptersError.classList.add('error-input-message');
            chaptersError.style.marginTop = '10px';
            chaptersError.style.marginLeft = '-7px';
            chaptersError.style.marginRight = '-0px';
            chaptersError.style.marginBottom = '-0px';
            liSection.insertAdjacentElement('beforeend', chaptersError);


            // Add "add chapter" and "add quiz"
            const addChapterButton = createStructureButton('chapter', sectionIndex, 'add-chapter', 'addChapter');
            buttonRow.appendChild(addChapterButton);

            if (localQuizEnabled == true) {

                // Only one quiz is allowed per section; either the quiz item is added, or the button is displayed.
                if (sectionItem.quiz && sectionItem.quiz != null) {
                    renderQuiz(ulSub, sectionIndex);
                } else {
                    const addChapterQuiz = createStructureButton('quiz', sectionIndex, 'add-quiz', 'addQuiz');
                    buttonRow.appendChild(addChapterQuiz);
                }
            }
        }
        else {
            sectionWrapper.appendChild(sectionIcon);
            sectionWrapper.appendChild(sectionDisplaySpan);
            liSection.appendChild(sectionWrapper);
        }


        const sectionLabel = document.createElement('div');
        sectionLabel.innerText = translations['section'][lang];
        sectionLabel.style.fontSize = '14px';
        sectionLabel.style.textAlign = 'center';
        sectionLabel.style.color = '#888';
        sectionLabel.style.marginBottom = '2px';
        ul.appendChild(sectionLabel);

        ul.appendChild(liSection);
    });

    container.appendChild(ul);


    const addSectionButton = createStructureButton('section', null, 'add-section', 'addSection');
    addSectionButton.style.marginTop = '10px';
    addSectionButton.style.paddingLeft = '3px';
    addSectionButton.style.paddingRight = '10px';
    container.appendChild(addSectionButton);


    // Section count policy
    const sectionsError = document.createElement('div');
    sectionsError.id = 'section-count-error-2';
    sectionsError.classList.add('error-input-message');
    sectionsError.style.marginTop = '5px';
    sectionsError.style.marginLeft = '0px';
    sectionsError.style.marginRight = '10px';
    sectionsError.style.marginBottom = '20px';
    container.appendChild(sectionsError);

    validStructurePolicies(masterContainer);

    return masterContainer;
}


// ---------------------------------------------------------
// Append the book header for the summary and keywords.
// ---------------------------------------------------------
function addBookHeaderSection(ul) {

    const sectionIndex = bookSectionIndex_Cover;
    const chapterIndex = bookSectionIndex_Chapter;

    const liSection = document.createElement('li');
    liSection.classList.add('book-structure');
    liSection.style.border = '0.5px solid #aaa';
    liSection.dataset.index = sectionIndex;

    const sectionWrapper = document.createElement('div');
    sectionWrapper.classList.add('struct-editor-input-wrapper');
    sectionWrapper.style.marginTop = '5px';
    sectionWrapper.style.paddingBottom = '10px';

    let sectionIcon = renderSectionIcon(true, false, false);


    // Display the title in text and edit mode with an 'Edit' button.
    const sectionDisplaySpan = document.createElement('div');
    sectionDisplaySpan.textContent = book.title; // translations['bookSummary'][lang];
    sectionDisplaySpan.style.fontWeight = 'bold';
    sectionDisplaySpan.classList.add('struct-editor-span-section-title');
    sectionDisplaySpan.style.fontSize = '14px';
    sectionDisplaySpan.style.marginRight = '40px';
    sectionDisplaySpan.style.fontWeight = 'normal';
    sectionDisplaySpan.id = `section-display-${sectionIndex}`;
    sectionDisplaySpan.classList.add('selectable');
    sectionDisplaySpan.style.cursor = 'pointer';
    sectionDisplaySpan.addEventListener('click', (event) => {

        event.stopPropagation();

        if (localOnSelectEvent != null) {
            g_elements.modificationStateLocked = true;
            localOnSelectEvent(sectionIndex, chapterIndex, -1);
            g_elements.modificationStateLocked = false;

            toggleLeftMainMenu();
        }
    });


    // Editing title
    const inputContainer = document.createElement('div');
    inputContainer.classList.add('structure-textarea-container');
    inputContainer.id = `struct-editor-section-${sectionIndex}`;

    let maxLen = profile.modelPolicies.book.titleLength.maximum;

    const sectionTextInput = document.createElement('textarea');
    sectionTextInput.classList.add('structure-textarea-edit');
    sectionTextInput.value = book.title;
    sectionTextInput.maxLength = maxLen;
    sectionTextInput.id = `struct-editor-section-input-${sectionIndex}`;
    inputContainer.appendChild(sectionTextInput);

    const error = document.createElement('div');
    error.id = `${sectionTextInput.id}-error`;
    error.classList.add('error-input-message');
    error.style.marginBottom = '4px';
    error.style.marginTop = '-4px';
    error.style.maxLength = maxLen;
    inputContainer.appendChild(error);

    appendRemainingChars(inputContainer, maxLen, sectionTextInput);


    // Context Menu
    sectionWrapper.appendChild(sectionIcon);
    sectionWrapper.appendChild(sectionDisplaySpan);
    sectionWrapper.appendChild(inputContainer);

    const opEditSection = () => toggleEditSection(sectionIndex);
    const opSaveSection = () => saveSection(sectionIndex);
    const opCancelSection = () => cancelEditSection(sectionIndex);

    createStructureMenu(sectionIndex, null, sectionWrapper, opEditSection, null, null, opSaveSection, opCancelSection);

    liSection.appendChild(sectionWrapper);


    const sectionLabel = document.createElement('div');
    sectionLabel.innerText = translations['bookHeaderSection'][lang];
    sectionLabel.style.fontSize = '14px';
    sectionLabel.style.textAlign = 'center';
    sectionLabel.style.color = '#888';
    sectionLabel.style.marginBottom = '2px';
    ul.appendChild(sectionLabel);

    ul.appendChild(liSection);
}


// ---------------------------------------------------------
// Create a button to add a chapter or a section.
// ---------------------------------------------------------
function createStructureButton(kind, index, prefix, textId) {

    const button = document.createElement('button');
    button.classList.add('struct-editor-button-label');
    button.classList.add('add-structure-button');
    button.style = "width: auto; padding-left: 3px; padding-right: 8px;";
    button.setAttribute('scope', 'struct-editor-treeview');

    const buttonDiv = document.createElement('div');
    buttonDiv.style.paddingTop = '15px';
    buttonDiv.style.paddingBottom = '15px';

    const image = document.createElement('img');

    if (kind == 'contentexit')
        image.src = '../images/icons8/id-59781-size-24-color-004085-2b86bad9.png';
    else
        image.src = '../images/icons8/ios-glyphs-24-004085-plus-2f7d1c80.png';

    image.alt = translations[textId][lang];
    image.style.paddingBottom = '12px';
    buttonDiv.appendChild(image);

    const text = document.createElement('span');
    text.style.fontSize = '15px';
    text.style.paddingLeft = '5px';
    text.style.paddingBottom = '2px';
    text.textContent = translations[textId][lang];
    buttonDiv.appendChild(text);

    button.appendChild(buttonDiv);

    if (kind == 'section') {
        button.id = `${prefix}-btn-section`;
        button.onclick = () => addSection();
    } else if (kind == 'chapter') {
        button.id = `${prefix}-btn-chapter-${index}`;
        button.onclick = () => addChapter(index);
    } else if (kind == 'content') {
        button.id = `${prefix}-btn-related-content`;
        button.onclick = () => addContent();
    } else if (kind == 'contentexit') {
        button.onclick = () => closeRelatedContentEditor();
    } else if (kind == 'quiz') {
        button.id = `${prefix}-btn-chapter-${index}`;
        button.onclick = () => addQuiz(index);
    }

    return button
}


// ------------------------------------------------------
// Render a chapter line definition into the structure
// ------------------------------------------------------
function renderSectionIcon(isBookHeader, isFirstSection, isLastSection) {

    if (isBookHeader) {

        const sectionIcon = document.createElement('img');
        sectionIcon.classList.add('struct-editor-icon-section');
        sectionIcon.src = '../images/icons8/id-98340-size-24-color-000000-67f7a490.png'
        return sectionIcon;

    } else if (isFirstSection) {

        const sectionIcon = document.createElement('img');
        sectionIcon.classList.add('struct-editor-icon-section');
        sectionIcon.src = '../images/icons8/id-10709-size-24-color-000000-2019d478.png'
        return sectionIcon;

    } else if (isLastSection) {

        const sectionIcon = document.createElement('img');
        sectionIcon.classList.add('struct-editor-icon-section');
        sectionIcon.src = '../images/icons8/id-189-size-24-color-000000-514c0964.png'
        return sectionIcon;

    }
}


// ------------------------------------------------------
// Render a chapter line definition into the structure
// ------------------------------------------------------
function renderBookChapter(container, sectionIndex, chapterItem, chapterIndex) {

    const liChapter = document.createElement('li');
    liChapter.classList.add('book-structure');
    liChapter.dataset.sectionIndex = sectionIndex;
    liChapter.dataset.chapterIndex = chapterIndex;

    const chapterWrapper = document.createElement('div');
    chapterWrapper.classList.add('struct-editor-input-wrapper');
    chapterWrapper.style.minHeight = '28px';

    const chapterIcon = document.createElement('img');
    chapterIcon.classList.add('struct-editor-icon-chapter');
    chapterIcon.style.height = '20px';
    chapterIcon.style.width = '20px';
    chapterIcon.src = '../images/icons8/id-11733-size-20-color-000000-c158cc74.png'


    // Display the subtitle and edit it with an 'Edit' button
    const chapterDisplayDiv = document.createElement('div');
    chapterDisplayDiv.id = `chapter-display-${sectionIndex}-${chapterIndex}`;
    chapterDisplayDiv.classList.add('struct-editor-span-chapter-title');
    chapterDisplayDiv.classList.add('input-hover-container');

    const chapterDisplaySpan = document.createElement('div');
    chapterDisplaySpan.textContent = chapterItem.title;
    chapterDisplaySpan.style.fontSize = '14px';
    chapterDisplaySpan.style.marginRight = '40px';

    if (localOnSelectEvent != null) {
        chapterDisplaySpan.classList.add('selectable');
        chapterDisplaySpan.style.cursor = 'pointer';
    }

    chapterDisplaySpan.addEventListener('click', (event) => {

        event.stopPropagation();

        if (localOnSelectEvent != null) {
            g_elements.modificationStateLocked = true;
            localOnSelectEvent(sectionIndex, chapterIndex, chapterItem.index);
            g_elements.modificationStateLocked = false;

            toggleLeftMainMenu();
        }
    });

    chapterDisplayDiv.appendChild(chapterDisplaySpan)

    // Chapter policy errors
    const chapterPolicyError = document.createElement('div');
    chapterPolicyError.id = `struct-editor-chapter-policy-${sectionIndex}-${chapterIndex}-error`;

    chapterPolicyError.classList.add('error-input-message');
    chapterPolicyError.style.marginBottom = '4px';
    chapterPolicyError.style.marginTop = '2px';
    chapterPolicyError.style.marginRight = '40px';
    chapterDisplayDiv.appendChild(chapterPolicyError);


    if (localBookStructureRelContEnabled == true) {
        const chapterDisplayHover = document.createElement('div');
        chapterDisplayHover.id = 'structure-hover-text'
        chapterDisplayHover.classList.add('hover-text');

        let synopsisLabel = translations['chapterSynopsis'][lang];

        const title = document.createElement('b');
        title.textContent = synopsisLabel;
        chapterDisplayHover.appendChild(title);
        chapterDisplayHover.appendChild(document.createElement('br'));
        chapterDisplayHover.appendChild(document.createElement('br'));

        const relatedContents = chapterItem.relatedContents ?? [];
        relatedContents.forEach((content, contentIndex) => {
            if (contentIndex > 0)
                chapterDisplayHover.appendChild(document.createElement('br'));

            chapterDisplayHover.appendChild(document.createTextNode(`- ${content}`));
        });

        chapterDisplayDiv.appendChild(chapterDisplayHover)
    }


    // Input text
    const inputContainer = document.createElement('div');
    inputContainer.classList.add('structure-textarea-container');
    inputContainer.id = `struct-editor-chapter-${sectionIndex}-${chapterIndex}`;

    let maxLen = profile.modelPolicies.book.chapters.titleLength.maximum;

    const chapterTextInput = document.createElement('textarea');
    chapterTextInput.classList.add('structure-textarea-edit');
    chapterTextInput.value = chapterItem.title;
    chapterTextInput.maxLength = maxLen;
    chapterTextInput.id = `struct-editor-chapter-input-${sectionIndex}-${chapterIndex}`;
    inputContainer.appendChild(chapterTextInput);

    // Input text error
    const chapterTextInputError = document.createElement('div');
    chapterTextInputError.id = `${chapterTextInput.id}-error`;
    chapterTextInputError.classList.add('error-input-message');
    chapterTextInputError.style.marginBottom = '4px';
    chapterTextInputError.style.marginTop = '-4px';
    chapterTextInputError.style.maxLength = maxLen;
    inputContainer.appendChild(chapterTextInputError);

    appendRemainingChars(inputContainer, maxLen, chapterTextInput);


    // Ajouter les éléments dans le wrapper
    chapterWrapper.appendChild(chapterIcon);
    chapterWrapper.appendChild(chapterDisplayDiv);
    chapterWrapper.appendChild(inputContainer);


    const opEditChapter = () => toggleEditChapter(sectionIndex, chapterIndex);
    const opDeleteChapter = () => deleteChapter(sectionIndex, chapterIndex);
    const opEditContents = () => editRelatedContentsChapter(sectionIndex, chapterIndex);
    const opSaveChapter = () => saveChapter(sectionIndex, chapterIndex);
    const opCancelChapter = () => cancelEditChapter(sectionIndex, chapterIndex);

    createStructureMenu(sectionIndex, chapterIndex, chapterWrapper, opEditChapter, opDeleteChapter, opEditContents, opSaveChapter, opCancelChapter);

    liChapter.appendChild(chapterWrapper);
    container.appendChild(liChapter);
}


// ------------------------------------------------------
// Render a quiz line into the structure
// ------------------------------------------------------
function renderQuiz(container, sectionIndex) {

    const liQuiz = document.createElement('li');
    liQuiz.classList.add('book-structure');
    liQuiz.dataset.sectionIndex = sectionIndex;

    const quizWrapper = document.createElement('div');
    quizWrapper.classList.add('struct-editor-input-wrapper');
    quizWrapper.style.minHeight = '28px';

    const quizIcon = document.createElement('img');
    quizIcon.classList.add('struct-editor-icon-chapter');
    quizIcon.style.height = '20px';
    quizIcon.style.width = '20px';
    quizIcon.src = '../images/icons8/id-L4BVGhb2FIiy-size-20-color-000000-a3df04de.png'


    // Display the subtitle and edit it with an 'Edit' button
    const quizDisplayDiv = document.createElement('div');
    quizDisplayDiv.id = `quiz-display-${sectionIndex}`;
    quizDisplayDiv.classList.add('struct-editor-span-chapter-title');
    quizDisplayDiv.classList.add('input-hover-container');

    const quizDisplaySpan = document.createElement('div');
    quizDisplaySpan.textContent = translations['quiz'][lang];
    quizDisplaySpan.style.fontSize = '14px';
    quizDisplaySpan.style.marginRight = '40px';

    if (localOnSelectEvent != null) {
        quizDisplaySpan.classList.add('selectable');
        quizDisplaySpan.style.cursor = 'pointer';
    }

    quizDisplaySpan.addEventListener('click', (event) => {

        event.stopPropagation();

        if (localOnSelectEvent != null) {
            g_elements.modificationStateLocked = true;
            localOnSelectEvent(sectionIndex, bookChapterIndex_Quiz);
            g_elements.modificationStateLocked = false;

            toggleLeftMainMenu();
        }
    });

    quizDisplayDiv.appendChild(quizDisplaySpan)

    // Quiz policy errors
    const quizPolicyError = document.createElement('div');
    quizPolicyError.id = `struct-editor-quiz-policy-${sectionIndex}-error`;

    quizPolicyError.classList.add('error-input-message');
    quizPolicyError.style.marginBottom = '4px';
    quizPolicyError.style.marginTop = '2px';
    quizPolicyError.style.marginRight = '40px';
    quizDisplayDiv.appendChild(quizPolicyError);

    quizWrapper.appendChild(quizIcon);
    quizWrapper.appendChild(quizDisplayDiv);

    const opDeleteQuiz = () => {
        localBookStructure.sections[sectionIndex].quiz = null;
        currentSectionIndex = bookSectionIndex_Cover;
        renderBookStructure();

        // Refresh to the cover page after quiz deletion.
        localOnSelectEvent(bookSectionIndex_Cover, null, null, false);
    };

    createStructureMenu(sectionIndex, null, quizWrapper, null, opDeleteQuiz, null, null, null);

    liQuiz.appendChild(quizWrapper);
    container.appendChild(liQuiz);
}


// ------------------------------------------------------
// Function to toggle between edit mode and display mode 
// for a section
// ------------------------------------------------------
function toggleEditSection(sectionIndex) {

    if (isBookEditing != null) return;
    isBookEditing = 'edit';

    showStructureSectionEditor(sectionIndex);

    disableChapterHover();

    var evt = function (event) {
        if (event.key === 'Enter') {
            saveSection(sectionIndex);
        } else if (event.key === 'Escape') {
            cancelEditSection(sectionIndex);
        }
    };

    // Intercept ESCAPE and ENTER
    const input = document.getElementById(`struct-editor-section-input-${sectionIndex}`);
    input.addEventListener('keydown', evt);
}


// ------------------------------------------------------
// Function to add a new section
// ------------------------------------------------------
function addSection() {

    // Section count policy
    let smax = profile.modelPolicies.book.sections.count.maximum;
    if (localBookStructure.sections.length >= smax + 2 /* intro + concl */) {

        document.querySelectorAll('[id^="section-count-error"]').forEach(err => {
            err.style.display = 'block';
            err.innerText = translations['sectionMaxReached'][lang].replace('{max}', smax);
        });

        const container = document.getElementById('left-main-menu');

        if (container && container.scrollHeight)
            container.scrollTop = container.scrollHeight;

        return;
    }


    const newSection = {
        title: "",
        chapters: [],
        etag: timeToString()
    };

    // We insert it before the last element to be before the conclusion
    localBookStructure.sections.splice(localBookStructure.sections.length - 1, 0, newSection);
    renderBookStructure();

    var sectionIndex = localBookStructure.sections.length - 2;
    isBookEditing = 'add';
    disableChapterHover();


    currentBurgerButton = document.getElementById(`structure-burger-menu-${sectionIndex}`);
    currentBurgerMenu = document.getElementById(`structure-menu-edit-${sectionIndex}`);

    document.querySelectorAll('.burger-button')
        .forEach(btn => btn.style.display = (btn != currentBurgerButton) ? 'none' : false);

    document.querySelectorAll('.add-structure-button').forEach(btn => btn.disabled = true);


    showStructureSectionEditor(sectionIndex);


    // Interception of ESCAPE and ENTER
    var evt = function (event) {
        if (event.key === 'Enter') {
            saveSection(sectionIndex);
        } else if (event.key === 'Escape') {
            cancelEditSection(sectionIndex);
        }
    };

    // Interception of ESCAPE and ENTER
    const input = document.getElementById(`struct-editor-section-input-${sectionIndex}`);
    input.addEventListener('keydown', evt);
}


// ------------------------------------------------------
// Show the text editor for the given section index
// ------------------------------------------------------
function showStructureSectionEditor(sectionIndex) {

    console.log(`struct-editor-section-${sectionIndex}`);
    const display = document.getElementById(`section-display-${sectionIndex}`);
    display.style.display = 'none';

    structureEditing = true;

    const inputContainer = document.getElementById(`struct-editor-section-${sectionIndex}`);
    inputContainer.style.display = 'inline-block';

    const input = document.getElementById(`struct-editor-section-input-${sectionIndex}`);
    input.setSelectionRange(0, 0);
    input.focus();
}


// ------------------------------------------------------
// Function to add the section's quiz.
// Only one quiz can be added per section.
// ------------------------------------------------------
function addQuiz(sectionIndex) {

    if (localBookStructure.sections[sectionIndex].quiz)
        return; // Already exists

    localBookStructure.sections[sectionIndex].quiz = { questions: [] };
    renderBookStructure();
}


// ------------------------------------------------------
// Function to add a new chapter
// ------------------------------------------------------
function addChapter(sectionIndex) {

    // Chapter count policy
    let cmax = profile.modelPolicies.book.chapters.count.maximum;
    if (localBookStructure.sections[sectionIndex].chapters.length >= cmax) {

        const cError = document.getElementById(`chapter-count-s${sectionIndex}-error`);
        cError.style.display = 'block';
        cError.innerText = translations['chapterMaxCountViolation'][lang].replace('{max}', cmax);

        return;
    }

    const newChapter = {
        title: "",
        relatedContents: [],
        content: "",
        etag: timeToString()
    };

    localBookStructure.sections[sectionIndex].chapters.push(newChapter);
    renderBookStructure();

    var chapterIndex = localBookStructure.sections[sectionIndex].chapters.length - 1;
    isBookEditing = 'add';
    disableChapterHover();

    currentBurgerButton = document.getElementById(`structure-burger-menu-${sectionIndex}-${chapterIndex}`);
    currentBurgerMenu = document.getElementById(`structure-menu-edit-${sectionIndex}-${chapterIndex}`);

    document.querySelectorAll('.burger-button')
        .forEach(btn => btn.style.display = (btn != currentBurgerButton) ? 'none' : false);

    document.querySelectorAll('.add-structure-button').forEach(btn => btn.disabled = true);

    showStructureChapterEditor(sectionIndex, chapterIndex);


    // Interception of ESCAPE and ENTER
    var evt = function (event) {
        if (event.key === 'Enter') {
            saveChapter(sectionIndex, chapterIndex);
        } else if (event.key === 'Escape') {
            cancelEditChapter(sectionIndex, chapterIndex);
        }
    };

    // Interception of ESCAPE and ENTER
    const input = document.getElementById(`struct-editor-chapter-input-${sectionIndex}-${chapterIndex}`);
    input.addEventListener('keydown', evt);
}


// ------------------------------------------------------
// Show the text editor for the given chapter index
// ------------------------------------------------------
function showStructureChapterEditor(sectionIndex, chapterIndex) {

    const display = document.getElementById(`chapter-display-${sectionIndex}-${chapterIndex}`);
    display.style.display = 'none';

    structureEditing = true;

    const inputContainer = document.getElementById(`struct-editor-chapter-${sectionIndex}-${chapterIndex}`);
    inputContainer.style.display = 'inline-block';

    const input = document.getElementById(`struct-editor-chapter-input-${sectionIndex}-${chapterIndex}`);
    input.setSelectionRange(0, 0);
    input.focus();
}


// ------------------------------------------------------
// Function to cancel the editing or addition of a subtitle
// ------------------------------------------------------
function cancelEditChapter(sectionIndex, chapterIndex) {

    if (isBookEditing === 'add') {
        // Supprimer le sous-titre si c'est un ajout
        localBookStructure.sections[sectionIndex].chapters.splice(chapterIndex, 1);
    }

    isBookEditing = null;
    structureEditing = false;

    renderBookStructure();
}


// ------------------------------------------------------
// Function to delete a subtitle
// ------------------------------------------------------
function deleteChapter(sectionIndex, chapterIndex) {

    // Chapter count policy
    let cmin = profile.modelPolicies.book.chapters.count.minimum;
    if (localBookStructure.sections[sectionIndex].chapters.length <= cmin) {

        const cError = document.getElementById(`chapter-count-s${sectionIndex}-error`);
        cError.style.display = 'block';
        cError.innerText = translations['chapterMinCountViolation'][lang].replace('{min}', cmin);

        return;
    }


    localBookStructure.sections[sectionIndex].chapters.splice(chapterIndex, 1);
    renderBookStructure();

    isBookEditing = null;
    structureEditing = false;

    localOnSelectEvent(bookSectionIndex_Cover, bookSectionIndex_Chapter, null);
}


// ------------------------------------------------------
// Function to save a section in edit mode
// ------------------------------------------------------
function saveSection(sectionIndex) {

    const input = document.getElementById(`struct-editor-section-input-${sectionIndex}`);
    const error = document.getElementById(`${input.id}-error`);
    const display = document.getElementById(`section-display-${sectionIndex}`);

    let min = sectionIndex == bookSectionIndex_Cover
        ? profile.modelPolicies.book.titleLength.minimum
        : profile.modelPolicies.book.sections.titleLength.minimum;

    if (input.value.trim() === "" || input.value.trim().length < min) {

        error.innerText = translations['titleMinLength'][lang].replace('{min}', min);
        error.style.display = 'block';
        return;
    }

    error.style.display = 'none';
    if (sectionIndex == bookSectionIndex_Cover)
        book.title = input.value;
    else
        localBookStructure.sections[sectionIndex].title = input.value;

    display.textContent = input.value; // Update the label with the new text

    isBookEditing = null;
    structureEditing = false;

    renderBookStructure();
}


// ------------------------------------------------------
// Function to cancel the editing or adding of a title
// ------------------------------------------------------
function cancelEditSection(sectionIndex) {

    if (isBookEditing === 'add') {
        localBookStructure.sections.splice(sectionIndex, 1); // Delete the title if it's an addition
    }

    isBookEditing = null;
    structureEditing = false;

    renderBookStructure();
}


// ------------------------------------------------------
// Function to delete a section
// ------------------------------------------------------
function deleteSection(sectionIndex) {

    // Section count policy
    let smin = profile.modelPolicies.book.sections.count.minimum;
    if (localBookStructure.sections.length <= smin + 2 /* intro + concl */) {

        document.querySelectorAll('[id^="section-count-error"]').forEach(err => {
            err.style.display = 'block';
            err.innerText = translations['sectionMinReached'][lang].replace('{min}', smin);
        });

        const container = document.getElementById('left-main-menu');
        container.scrollTop = 0;

        return;
    }


    localBookStructure.sections.splice(sectionIndex, 1);
    renderBookStructure();

    if (localOnSelectEvent != null)
        localOnSelectEvent(bookSectionIndex_Cover, bookSectionIndex_Chapter, null);
}


// ------------------------------------------------------
// Function to toggle between edit and view mode for a chapter
// ------------------------------------------------------
function toggleEditChapter(sectionIndex, chapterIndex) {

    if (isBookEditing != null) return;

    isBookEditing = 'edit';

    showStructureChapterEditor(sectionIndex, chapterIndex);

    disableChapterHover();

    // Interception of ESCAPE and ENTER
    var evt = function (event) {
        if (event.key === 'Enter') {
            saveChapter(sectionIndex, chapterIndex);
        } else if (event.key === 'Escape') {
            cancelEditChapter(sectionIndex, chapterIndex);
        }
    };

    // Interception of ESCAPE and ENTER
    const input = document.getElementById(`struct-editor-chapter-input-${sectionIndex}-${chapterIndex}`);
    input.addEventListener('keydown', evt);
}


// ------------------------------------------------------
// Function to save an edited subtitle
// ------------------------------------------------------
function saveChapter(sectionIndex, chapterIndex) {

    const input = document.getElementById(`struct-editor-chapter-input-${sectionIndex}-${chapterIndex}`);
    const error = document.getElementById(`${input.id}-error`);
    const display = document.getElementById(`chapter-display-${sectionIndex}-${chapterIndex}`);

    let min = profile.modelPolicies.book.chapters.titleLength.minimum;

    if (input.value.trim() === "" || input.value.trim().length < min) {
        error.innerText = translations['titleMinLength'][lang].replace('{min}', min);
        error.style.display = 'block';
        return;
    }

    localBookStructure.sections[sectionIndex].chapters[chapterIndex].title = input.value;
    display.textContent = input.value;

    isBookEditing = null;
    structureEditing = false;

    renderBookStructure();
}


// ------------------------------------------------------
// Disable the display of the list of information related 
// to a chapter.
// ------------------------------------------------------
function disableChapterHover() {

    const divs = document.querySelectorAll('#structure-hover-text');
    divs.forEach(div => {
        div.style.display = 'none'
        div.className = '';
    });
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validBookStructureData() {

    return !structureEditing && isRelContentEditorView == null;
}


// ----------------------------------------------
// Validates the section and chapter count policies.
// ----------------------------------------------
function validStructurePolicies(container) {

    let smin = profile.modelPolicies.book.sections.count.minimum;
    let smax = profile.modelPolicies.book.sections.count.maximum;
    let cmin = profile.modelPolicies.book.chapters.count.minimum;
    let cmax = profile.modelPolicies.book.chapters.count.maximum;
    let rmin = profile.modelPolicies.book.synopsys.count.minimum;
    let rmax = profile.modelPolicies.book.synopsys.count.maximum;

    const sectionErrors = container.querySelectorAll('[id^="section-count-error"]');

    // Section count policies
    if (localBookStructure.sections.length < smin + 2 /* intro + concl */) {

        sectionErrors.forEach(err => {
            err.innerText = translations['sectionMinCountViolation'][lang].replace('{min}', smin);
            err.style.display = 'block';
        });

    } else if (localBookStructure.sections.length > smax + 2 /* intro + concl */) {

        sectionErrors.forEach(err => {
            err.innerText = translations['sectionMaxCountViolation'][lang].replace('{max}', smax);
            err.style.display = 'block';
        });

    } else {

        sectionErrors.forEach(err => err.style.display = 'none');
    }


    // Chapter count policies
    localBookStructure.sections.forEach((section, sectionIndex) => {

        var isFirstSection = sectionIndex === 0; // Intro
        var isLastSection = sectionIndex === localBookStructure.sections.length - 1; // Conclusion

        if (isFirstSection == false && isLastSection == false) {

            const cError = container.querySelector(`[id="chapter-count-s${sectionIndex}-error"]`);

            if (section.chapters.length < cmin) {

                cError.innerText = translations['chapterMinCountViolation'][lang].replace('{min}', cmin);
                cError.style.display = 'block';

            } else if (section.chapters.length > cmax) {

                cError.innerText = translations['chapterMaxCountViolation'][lang].replace('{max}', cmax);
                cError.style.display = 'block';

            } else {
                cError.style.display = 'none';
            }
        }

        // For each chapters (synopsis)
        if (localBookStructureRelContEnabled == true)
            section.chapters.forEach((chapter, chapterIndex) => {

                if (chapter.relatedContents == null || chapter.relatedContents.length == 0)
                    return;

                const rError = container.querySelector(`[id="struct-editor-chapter-policy-${sectionIndex}-${chapterIndex}-error"]`);

                if (localBookStructureRelContEnabled == true && chapter.relatedContents.length < rmin) {

                    rError.innerText = translations['chapterRetContMinCountViolation'][lang];
                    rError.style.display = 'block';

                } else if (localBookStructureRelContEnabled == true && chapter.relatedContents.length > rmax) {

                    rError.innerText = translations['chapterRetContMaxCountViolation'][lang];
                    rError.style.display = 'block';

                } else {
                    rError.style.display = 'none';
                }
            });
    });
}
