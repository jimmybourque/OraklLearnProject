var defaultZoomState = null;


window.addEventListener("load", function () {

    (async () => {

        // To address performance issues, globalize elements for repeated
        g_elements.statusText = document.getElementById('status-text');
        g_elements.statusText.style.backgroundColor = '#ccc';
        g_elements.statusText.style.color = 'black';

        g_elements.editingAlert = document.getElementById('editing-global-alert');
        g_elements.sessionAlert = document.getElementById('session-alert');
        g_elements.positionAlert = document.getElementById('position-alert');
        g_elements.positionAlert.style.backgroundColor = '#777';
        g_elements.wordCountAlert = document.getElementById('word-count-alert');
        g_elements.wordCountAlert.style.backgroundColor = '#777';
        g_elements.chapterIndexAlert = document.getElementById('chapter-index-alert');
        g_elements.chapterIndexAlert.style.backgroundColor = '#777';
        g_elements.textLengthAlert = document.getElementById('text-length-alert');
        g_elements.textLengthAlert.style.backgroundColor = '#777';

        g_elements.previewActive = false;
        g_elements.modificationStateLocked = false;

        document.title = translationsbe['bookEditor'][lang];

        switchLanguage();
        buildTopMenu('bookreader');
        showSmallScreenEditorWarning();

        await loadUserProfile();

        editor = initializeEditor();

        // If the bid is specified in the URL, load the book...
        var bid = new URLSearchParams(window.location.search).get("bid");

        if (bid) {

            g_elements.statusText.innerText = translationsbe['bookLoading'][lang];

            await loadBook(bid);

            document.title = book.title;
            g_elements.statusText.innerText = translationsbe['bookLoaded'][lang];

            markEditorSaved();

        } else if (await getCache()) {

            g_elements.modificationStateLocked = true;
            await loadView(bookSectionIndex_Cover, bookSectionIndex_Chapter, -1);
            g_elements.modificationStateLocked = false;

            updateToolBarStates();

            g_elements.statusText.style.backgroundColor = '#ccc';
            g_elements.statusText.innerText = translationsbe['statusbarReady'][lang];

            markEditorModified();
            markBookCached();
        }

        updateToolBarStates();
        initializeContentHistory();
    })();
});


function syncActiveContent() {

    if (currentSectionIndex != null && currentChapterIndex != null) {

        if (currentChapterIndex == bookChapterIndex_Quiz) {

            // Nothing to do because the information is synchronized as actions are performed.

        } else if (currentSectionIndex == bookSectionIndex_Cover) {

            book.summary = easyMDE.codemirror.getValue();

        } else {

            book.sections[currentSectionIndex].chapters[currentChapterIndex].content = easyMDE.codemirror.getValue();
        }
    }
}


// ----------------------------------------------------------
// Load a a book's content or a section's quiz.
// ----------------------------------------------------------
async function loadView(sectionIndex, chapterIndex, chapterNo, applyValidation = true) {

    console.log(`sectionIndex=${sectionIndex}, chapterIndex=${chapterIndex}, chapterNo=${chapterNo}, applyValidation=${applyValidation}`);

    if (applyValidation && isCurrentViewValid() == false) {
        toggleLeftMainMenu();
        return;
    }

    syncActiveContent();

    currentSectionIndex = sectionIndex;
    currentChapterIndex = chapterIndex;
    easyMDEModified = false;

    const imageView = document.getElementById('imageView');
    const imageViewHeader = document.getElementById('imageViewHeader');
    const imageViewHolder = document.getElementById('imageViewHolder');
    const titleInputHeader = document.getElementById('partTitleHeader');
    const titleInput = document.getElementById('partTitleText');
    const keywords = document.getElementById('partkeywords');
    const keywordsInputHeader = document.getElementById('partKeyWordsHeader');
    const contentHeader = document.getElementById('partContentHeader');
    const externalRefsHeader = document.getElementById('partExternalRefHeader');
    const externalRefs = document.getElementById('partExternalRefs');


    // Image, Title, keywords, external references
    imageView.style.display = 'none';

    externalRefsHeader.style.display = 'none';
    externalRefs.style.display = 'none';

    keywordsInputHeader.style.display = 'none';
    keywords.style.display = 'none';

    titleInputHeader.style.display = 'none';
    titleInput.style.display = 'none';

    if (currentSectionIndex == bookSectionIndex_Cover) {

        easyMdeMaxLength = profile.modelPolicies.book.summaryLength.maximum;

        titleInputHeader.innerText = translationsbe['bookTitleHeader'][lang];
        titleInputHeader.style.display = null;
        titleInput.value = book.title;
        titleInput.minLength = profile.modelPolicies.book.titleLength.minimum;
        titleInput.maxLength = profile.modelPolicies.book.titleLength.maximum;
        titleInput.style.display = null;

        contentHeader.innerText = translationsbe['bookSummaryHeader'][lang];

        keywordsInputHeader.innerText = translationsbe['bookKeyWords'][lang];
        keywordsInputHeader.style.display = null;
        keywords.style.display = null;

        refreshViewTags();

        // Image
        imageViewHeader.innerText = translationsbe['bookCoverImageHeader'][lang];
        imageView.style.display = null;

        if (book.imageUrl != null) {
            imageViewHolder.src = book.imageUrl;
            imageView.setAttribute('data-has-image', 'yes');
            zoomImage('in', true);
        } else {
            imageViewHolder.src = createBase64XImageURL();
            imageView.setAttribute('data-has-image', 'no');
        }

    } else if (currentChapterIndex == bookChapterIndex_Quiz) {

        refreshViewQuiz();

    } else { // It's a chapter content

        externalRefsHeader.innerText = translationsbe['externalRefsHeader'][lang];
        externalRefsHeader.style.display = null;
        externalRefs.style.display = null;

        refreshViewExternalRefs();

        easyMdeMaxLength = profile.modelPolicies.book.chapters.contentLength.maximum;


        // Image
        imageViewHeader.innerText = translationsbe['chapterImageHeader'][lang];
        imageView.style.display = null;

        if (book.sections[sectionIndex].chapters[chapterIndex].imageUrl != null) {
            imageViewHolder.src = book.sections[sectionIndex].chapters[chapterIndex].imageUrl;
            imageView.setAttribute('data-has-image', 'yes');
            zoomImage('in', true);
        } else {
            imageViewHolder.src = createBase64XImageURL();
            imageView.setAttribute('data-has-image', 'no');
        }


        // Data
        titleInputHeader.innerText = translationsbe['chapterTitleHeader'][lang];
        titleInputHeader.style.display = null;
        titleInput.value = book.sections[sectionIndex].chapters[chapterIndex].title;
        titleInput.minLength = profile.modelPolicies.book.chapters.titleLength.minimum;
        titleInput.maxLength = profile.modelPolicies.book.chapters.titleLength.maximum;
        titleInput.style.display = null;

        contentHeader.innerText = translationsbe['chapterContentHeader'][lang];
    }

    // Is viewing the introduction or conclusion?
    if (currentSectionIndex == 0 || currentSectionIndex == book.sections.length - 1) {
        titleInput.style.backgroundColor = '#eee';
        titleInput.disabled = true;
        imageView.style.display = 'none';
    } else {
        titleInput.style.backgroundColor = null;
        titleInput.disabled = false;
    }


    document.getElementById('content-container').style.display = '';


    // -------------------------------------------------------------
    // Status Bar Indicators
    // -------------------------------------------------------------

    g_elements.sessionAlert.style.display = '';
    g_elements.positionAlert.style.display = '';
    g_elements.wordCountAlert.style.display = '';
    g_elements.editingAlert.style.display = '';
    g_elements.chapterIndexAlert.style.display = '';
    g_elements.chapterIndexAlert.style.display = '';
    g_elements.textLengthAlert.style.display = '';

    if (sectionIndex == bookSectionIndex_Cover) {

        g_elements.chapterIndexAlert.innerText = translations['summary'][lang];

    } else if (currentChapterIndex == bookChapterIndex_Quiz) {

        g_elements.chapterIndexAlert.innerText = translations['quiz'][lang];

    } else { // It's a chapter content

        if (chapterNo)
            g_elements.chapterIndexAlert.innerText = `s${sectionIndex}:c${chapterNo}`;
        else
            g_elements.chapterIndexAlert.innerText = `s${sectionIndex}`;
    }


    // -------------------------------------------------------------
    // Content and KPI (Key Performance Indicators)
    // -------------------------------------------------------------

    // Book summary or chapter content?
    if (currentSectionIndex == bookSectionIndex_Cover) {

        document.getElementById('content-container').style.display = null;
        document.getElementById('quiz-container').style.display = 'none';

        editor.value(book.summary);

        if (book.kpiReport)
            renderContentKpiMeasures(book.kpiReport);
        else
            document.getElementById("contentKpiToolbox").style.display = 'none';

    } else if (currentChapterIndex == bookChapterIndex_Quiz) {

        document.getElementById('content-container').style.display = 'none';
        document.getElementById('quiz-container').style.display = null;

        editor.value('');

    } else {

        document.getElementById('content-container').style.display = null;
        document.getElementById('quiz-container').style.display = 'none';

        editor.value(book.sections[sectionIndex].chapters[chapterIndex].content);

        if (book.sections[sectionIndex].chapters[chapterIndex].kpiReport)
            renderContentKpiMeasures(book.sections[sectionIndex].chapters[chapterIndex].kpiReport);
        else
            document.getElementById("contentKpiToolbox").style.display = 'none';
    }


    restoreEditingView();
    updateToolBarStates();

    document.getElementById('content-container').scrollTop = 0;
}


// ----------------------------------------------------------
// Display the list of the book's keywords.
// ----------------------------------------------------------
function refreshViewTags() {

    function removeTag(tag) {
        const index = book.tags.findIndex(item => item === tag);
        if (index !== -1) {
            book.tags.splice(index, 1);
            markEditorModified();
        }
    }


    document.getElementById('tagsNotRenderable').style.display = null;

    const container = document.getElementById('partKeyWords');
    container.innerHTML = '';

    const addKey = document.getElementById('partAddKeyword');
    addKey.innerText = '';

    const tags = document.createElement('div');
    tags.classList.add('items-horizontal');
    container.appendChild(tags);


    // Display each book keywords
    book.tags.forEach(tag => {

        const item = document.createElement('div');
        item.classList.add('list-inner-item');
        tags.appendChild(item);

        const label = document.createElement('div');
        label.innerText = tag;
        item.appendChild(label);

        const image = document.createElement('img');
        image.src = '../images/icons8/id-83143-size-18-color-3f6f68-28187e68.png';
        item.appendChild(image);


        image.addEventListener('click', (e) => {

            e.stopPropagation();
            removeTag(label.innerText);
            item.remove();
        })
    });


    // Add a new keywords
    const addImage = document.createElement('img');
    addImage.classList.add('inner-add-image');
    addImage.src = '../images/icons8/id-84991-size-20-color-3f6f68-9279d90c.png';
    addImage.addEventListener('click', (e) => {

        e.stopPropagation();
        addImage.style.display = 'none';
        renderAddingKeywords(addKey, addImage);
    });
    container.appendChild(addImage);
}


// ----------------------------------------------------------
// Display the list of the chapter's external references.
// ----------------------------------------------------------
function refreshViewExternalRefs() {

    if (book.sections[currentSectionIndex].chapters[currentChapterIndex].externalReferences == null)
        book.sections[currentSectionIndex].chapters[currentChapterIndex].externalReferences = [];

    var externalReferences = book.sections[currentSectionIndex].chapters[currentChapterIndex].externalReferences;

    function removeReference(reference) {

        const index = externalReferences.findIndex(item => item == reference);
        if (index !== -1) {
            externalReferences.splice(index, 1);
            markEditorModified();
        }
    }


    document.getElementById('externalRefNotRenderable').style.display = null;

    const container = document.getElementById('partExternalRefsItems');
    container.innerHTML = '';

    const editingContainer = document.getElementById('partAddExternalRef');
    editingContainer.innerText = '';

    const references = document.createElement('div');
    references.classList.add('items-vertical');
    container.appendChild(references);


    // Display each chapter's references
    externalReferences.forEach((reference, index) => {

        const item = document.createElement('div');
        item.classList.add('list-inner-item');
        item.style.position = 'relative';
        item.style.width = '100%';
        item.style.maxWidth = '700px';
        references.appendChild(item);

        const label = document.createElement('div');
        label.innerText = referenceToString(reference);
        label.style.marginRight = '28px';
        item.appendChild(label);

        const opEdit = () => { item.innerHTML = ''; renderAddingExternalRef(item, reference, true); };
        const opDelete = () => { removeReference(reference); item.remove(); };

        createExternalReferenceMenu(index, item, opEdit, opDelete);
    });

    addExternalReferenceButton(container, editingContainer);
}


// ----------------------------------------------------------
// Add the 'add a reference' button.
// ----------------------------------------------------------
function addExternalReferenceButton(buttonContainer, editingContainer) {

    const addImageDiv = document.createElement('div');
    addImageDiv.classList.add('add-ext-ref-button');
    addImageDiv.classList.add('labeled-button');
    addImageDiv.addEventListener('click', (e) => {

        e.stopPropagation();
        addImageDiv.style.display = 'none';
        clearMenus();
        renderAddingExternalRef(editingContainer);
    });
    buttonContainer.append(addImageDiv);

    const addImage = document.createElement('img');
    addImage.src = '../images/icons8/ios-glyphs-22-3f6f68-plus-1d3a6f81.png';
    addImage.style.cursor = 'inherit';
    addImage.style.height = '24px';
    addImage.style.width = '24px';
    addImageDiv.appendChild(addImage);

    const addImageLabel = document.createElement('label');
    addImageLabel.innerText = translationsbe['addExternalReferenceButton'][lang];
    addImageDiv.appendChild(addImageLabel);
}


// ---------------------------------------------------------
// Display the burger button only for the current row.
// Otherwise, all buttons are visible.
// ---------------------------------------------------------
function setExternalReferencesMenuStates(burgerButton) {

    if (currentExtRefBurgerButton != null && currentExtRefBurgerButton != burgerButton)
        currentExtRefBurgerButton = null;

    if (currentExtRefBurgerMenu != null) {
        currentExtRefBurgerMenu.style.display = 'none';
        currentExtRefBurgerMenu = null;
    }
}


// ---------------------------------------------------------
// Create the visible element for a menu option.
// ---------------------------------------------------------
function createExternalReferenceContextMenu(prefix, index) {

    const menu = document.createElement('div');
    menu.id = `${prefix}-${index}`;
    menu.classList.add('menu-ext-ref-container');
    menu.style.display = 'none';
    menu.style.position = 'absolute';
    menu.style.top = 'calc(100% - 11px)'; // Left and above the burger button
    menu.style.width = '100px';
    menu.style.left = 'calc(100% - 145px)';
    menu.style.zIndex = '10000';

    return menu;
}


// ---------------------------------------------------------
// Create the visible element for a menu option.
// ---------------------------------------------------------
function createExternalReferenceMenu(extRefIndex, wrapper, opEdit, opDelete) {

    const burgerButton = document.createElement('div');
    burgerButton.classList.add('ext-ref-burger-button');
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
    const readModeMenu = createExternalReferenceContextMenu('ext-ref-menu', 'read');
    appendBookEditorMenu(burgerButton, readModeMenu, 'editMenu', opEdit, true);
    appendMenuLine(readModeMenu);
    appendBookEditorMenu(burgerButton, readModeMenu, 'deleteMenu', opDelete, false);

    burgerButton.id = `ext-ref-burger-menu-${extRefIndex}`;

    // Toggle the menu on click of the burger button
    burgerButton.addEventListener('click', (e) => {

        e.stopPropagation();

        if (isExtRefEditing == true && currentExtRefBurgerButton != burgerButton)
            return;

        setExternalReferencesMenuStates(burgerButton);

        readModeMenu.style.display = isExtRefEditing == false ? (readModeMenu.style.display == 'none' ? 'block' : 'none') : 'none';

        if (readModeMenu.style.display == 'block') {

            currentExtRefBurgerButton = burgerButton;
            currentExtRefBurgerMenu = readModeMenu;

        } else {

            burgerButton.style.backgroundColor = null;
            readModeMenu.style.display = 'none';
        }
    });

    container.appendChild(burgerButton);
    container.appendChild(readModeMenu);

    wrapper.appendChild(container);
}


// ---------------------------------------------------------
// Generic function to add a menu option to the specified menu
// ---------------------------------------------------------
function appendBookEditorMenu(burgerButton, menu, labelId, operation, hide, isEnabled = true) {

    const _oper = () => {

        document.querySelectorAll('.quiz-question-burger-button')
            .forEach(btn => btn.style.display = (btn != burgerButton && hide) ? 'none' : false);

        document.querySelectorAll('.ext-ref-burger-button')
            .forEach(btn => btn.style.display = (btn != burgerButton && hide) ? 'none' : false);

        document.querySelectorAll('.add-ext-ref-burger-button')
            .forEach(btn => btn.style.display = (btn != burgerButton && hide) ? 'none' : false);

        operation();

        menu.style.display = 'none';
    };

    const option = document.createElement('div');
    option.classList.add('menu');
    option.innerText = translations[labelId][lang];
    option.style.marginBottom = '2px';
    option.style.cursor = isEnabled ? 'pointer' : null;
    option.style.backgroundColor = isEnabled ? null : '#808080';

    if (isEnabled)
        option.addEventListener('click', (e) => _oper());

    menu.appendChild(option);
}


// ----------------------------------------------------------
// Render the element for adding keywords.
// ----------------------------------------------------------
function renderAddingKeywords(container) {

    container.classList.add('keyword-editor');

    document.querySelectorAll('.list-inner-item img').forEach(img => {

        img.style.cursor = 'default';
        img.src = '../images/icons8/id-83143-size-18-color-aaaaaa-ff15c079.png';

        img.addEventListener('click', function (e) {
            e.stopImmediatePropagation();
            e.preventDefault();
        }, true); // useCapture = true
    });

    const input = document.createElement('input');
    input.classList.add('chapter-title');
    input.classList.add('keyword-input');
    input.type = 'text';
    input.style.width = '100%';
    input.style.maxWidth = '200px';
    input.style.boxShadow = 'unset';
    input.minLength = profile.modelPolicies.book.chapters.titleLength.minimum;
    input.maxLength = profile.modelPolicies.book.chapters.titleLength.maximum;
    input.placeholder = translationsbe['writeKeyword'][lang];
    container.appendChild(input);

    const saveImage = document.createElement('button');
    saveImage.classList.add('inner-adding-button');
    saveImage.classList.add('keyword-action-button');
    saveImage.innerText = translationsbe['confirmButton'][lang];
    container.appendChild(saveImage);

    const cancelImage = document.createElement('button');
    cancelImage.classList.add('inner-adding-button');
    cancelImage.classList.add('keyword-action-button');
    cancelImage.innerText = translationsbe['cancelButton'][lang];
    container.appendChild(cancelImage);

    var cancel = function (e) {

        e.stopPropagation();
        refreshViewTags();
    }

    var save = function (e) {

        e.stopPropagation();

        if (input.value == '') {
            statusbarFromId('missingTagValue', 'warning');
            return;
        }

        if (input.value.length < input.minLength || input.value.length > input.maxLength) {
            statusbarFromId('textTagLengthViolation', 'warning', null,
                [
                    { key: '{min}', value: input.minLength },
                    { key: '{max}', value: input.maxLength }
                ]);
            return;
        }

        book.tags.push(input.value);
        statusbarFromId('tagAdded');
        refreshViewTags();
        markEditorModified();
    }

    var keydown = function (e) {
        if (e.key === 'Enter') save(e);
        else if (e.key === 'Escape') cancel(e);
    };

    saveImage.addEventListener('click', save);
    cancelImage.addEventListener('click', cancel);
    input.addEventListener('keydown', keydown);

    input.focus();
}


// ----------------------------------------------------------
// Render the element for adding an external reference.
// ----------------------------------------------------------
function renderAddingExternalRef(container, reference = null, isadding = false) {

    // Temporarily disable external reference buttons
    document.querySelectorAll('.list-inner-item img').forEach(img => {

        img.style.cursor = 'default';

        img.addEventListener('click', function (e) {
            e.stopImmediatePropagation();
            e.preventDefault();
        }, true); // useCapture = true
    });

    // Create two rows of inputs...
    const column = document.createElement('div');
    column.classList.add('external-reference-editor');
    column.style.display = 'flex';
    column.style.flexDirection = 'column';
    container.appendChild(column);


    var cancel = function (e) {
        e.stopPropagation();
        isExtRefEditing = false;
        refreshViewExternalRefs();
    }

    var save = function (e) {
        e.stopPropagation();

        const title = container.querySelector('[data-kind="title"]');
        const authors = container.querySelectorAll('[data-kind="author"]');
        const publisher = container.querySelector('[data-kind="publisher"]');
        const parutiondate = container.querySelector('[data-kind="parutiondate"]');

        var data = {
            title: title.value,
            author: [...authors].filter(author => author.value != '').map(author => author.value),
            parutiondate: parutiondate.value,
            publisher: publisher.value
        };

        function validLength(element, name) {

            if (element.value != null && element.value != '' &&
                (element.value.length < element.minLength || element.value.length > element.maxLength)) {

                statusbarFromId('externalRefLengthViolation', 'warning', null,
                    [
                        { key: '{min}', value: element.minLength },
                        { key: '{max}', value: element.maxLength },
                        { key: '{name}', value: translationsbe[name][lang] }
                    ]);
                return false;
            }
            return true;
        }

        if (!validLength(title, 'writeTitle') || !validLength(parutiondate, 'writeDate') ||
            !validLength(publisher, 'writePublisher') ||
            ![...authors].every(author => validLength(author, 'writeAuthor')))
            return;

        if (data.title == null || data.title == '') {
            statusbarFromId('missingExternalReferenceTitle', 'warning');
            return;
        }

        if ((data.author[0] == null || data.author[0] == '') && (data.publisher == null || data.publisher == '')) {
            statusbarFromId('missingExternalReferenceNominal', 'warning');
            return;
        }

        if (!isadding)
            book.sections[currentSectionIndex].chapters[currentChapterIndex].externalReferences.push(data);
        else {
            reference.title = data.title;
            reference.author = data.author;
            reference.parutiondate = data.parutiondate;
            reference.publisher = data.publisher;
        }

        isExtRefEditing = false;
        refreshViewExternalRefs();
        markEditorModified();
        statusbarFromId('externalReferenceAdded');
    }

    var keydown = function (e) {
        if (e.key === 'Enter') save(e);
        else if (e.key === 'Escape') cancel(e);
    };

    function addRow() {
        const row = document.createElement('div');
        row.classList.add('external-reference-editor-row');
        row.style.display = 'flex';
        row.style.flexDirection = 'row';
        row.style.alignItems = 'center';
        column.appendChild(row);
        return row;
    }

    function addInput(parent, label, width, minLength, maxLength, kind) {

        const input = document.createElement('input');
        input.classList.add('chapter-title');
        input.classList.add('external-reference-input');
        input.classList.add(`external-reference-input-${kind}`);
        input.type = 'text';
        input.style.width = width;
        input.style.boxShadow = 'unset';
        input.minLength = minLength;
        input.maxLength = maxLength;
        input.style.marginLeft = '1px';
        input.style.marginRight = '1px';
        input.setAttribute('data-kind', kind);
        input.placeholder = translationsbe[label][lang];
        input.addEventListener('keydown', keydown);

        parent.appendChild(input);
        return input;
    }

    const row1 = addRow();
    const row2 = addRow();


    // > The user has the option to add several authors.
    const authors = document.createElement('div');
    authors.classList.add('external-reference-authors');
    authors.style.display = 'flex';
    authors.style.flexDirection = 'row';
    row1.appendChild(authors);

    if (reference == null || reference.author == null || reference.author.length == 0) {
        addInput(authors, 'writeAuthor', '150px',
            profile.modelPolicies.book.externalReferences.authorLength.minimum,
            profile.modelPolicies.book.externalReferences.authorLength.maximum, 'author');
    } else {

        reference.author.forEach(aut => {

            const author = addInput(authors, 'writeAuthor', '150px',
                profile.modelPolicies.book.externalReferences.authorLength.minimum,
                profile.modelPolicies.book.externalReferences.authorLength.maximum, 'author');
            author.value = aut;
        });
    }

    const addAuthor = document.createElement('img');
    addAuthor.style.height = '20px';
    addAuthor.style.width = '20px';
    addAuthor.style.marginBottom = '5px';
    addAuthor.style.cursor = 'pointer';
    addAuthor.src = '../images/icons8/id-84991-size-20-color-3f6f68-9279d90c.png';
    addAuthor.addEventListener('click', (e) => {

        e.stopPropagation();

        const author = addInput(authors, 'writeAuthor', '150px',
            profile.modelPolicies.book.externalReferences.authorLength.minimum,
            profile.modelPolicies.book.externalReferences.authorLength.maximum, 'author');
        author.style.marginLeft = '1px';
        author.focus();

        // The 'add' button is hidden once the maximum authors are reached.
        let count = container.querySelectorAll('[data-kind="author"]').length;
        if (count >= profile.modelPolicies.book.externalReferences.authorCount.maximum)
            addAuthor.style.display = 'none';
    });
    row1.appendChild(addAuthor);

    const date = addInput(row2, 'writeDate', '90px',
        profile.modelPolicies.book.externalReferences.parutionDateLength.minimum,
        profile.modelPolicies.book.externalReferences.parutionDateLength.maximum, 'parutiondate');
    if (reference != null) date.value = reference.parutiondate;

    const title = addInput(row2, 'writeTitle', '300px',
        profile.modelPolicies.book.externalReferences.titleLength.minimum,
        profile.modelPolicies.book.externalReferences.titleLength.maximum, 'title');
    if (reference != null) title.value = reference.title;

    const publisher = addInput(row2, 'writePublisher', '139px',
        profile.modelPolicies.book.externalReferences.publisherLength.minimum,
        profile.modelPolicies.book.externalReferences.publisherLength.maximum, 'publisher');
    if (reference != null) publisher.value = reference.publisher;


    // The user may save or discard changes during edit mode.
    const saveImage = document.createElement('button');
    saveImage.classList.add('inner-adding-button');
    saveImage.classList.add('external-reference-action-button');
    saveImage.innerText = translationsbe['confirmButton'][lang];
    saveImage.style.marginLeft = '1px';
    saveImage.style.marginRight = '1px';
    saveImage.addEventListener('click', save);
    row2.appendChild(saveImage);

    const cancelImage = document.createElement('button');
    cancelImage.classList.add('inner-adding-button');
    cancelImage.classList.add('external-reference-action-button');
    cancelImage.innerText = translationsbe['cancelButton'][lang];
    cancelImage.style.marginLeft = '1px';
    cancelImage.addEventListener('click', cancel);
    row2.appendChild(cancelImage);

    isExtRefEditing = true;
    document.querySelector('.add-ext-ref-button').style.display = 'none';

    container.querySelector('[data-kind="author"]').focus();

    let count = container.querySelectorAll('[data-kind="author"]').length;
    if (count >= profile.modelPolicies.book.externalReferences.authorCount.maximum)
        addAuthor.style.display = 'none';
}


// ----------------------------------------------------------
// Displays the load-book popup
// ----------------------------------------------------------
async function loadBookModal() {

    if (await getBooks()) {

        function normalizeString(str) {
            return str.normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase();
        }

        const bookList = document.getElementById('openBookList');
        bookList.innerHTML = ''; // clear

        const collectionContainer = document.createElement('div');
        collectionContainer.classList.add('collection-Container');

        const collectionItem = document.createElement('div');


        // Add search bar
        const searchLabel = document.createElement('div');
        searchLabel.innerText = translationsbe['filter'][lang];
        collectionContainer.appendChild(searchLabel);

        const search = document.createElement('input');
        search.classList.add('collection-search-bar');
        search.id = 'collection-search-right';
        search.type = 'text';
        search.addEventListener('click', (e) => e.stopPropagation());
        search.addEventListener("input", () => {
            let searchValue = normalizeString(search.value);
            let innerDivs = collectionItem.querySelectorAll(".collection-item-holder");

            innerDivs.forEach(div => {

                if (normalizeString(div.firstChild.innerText).includes(searchValue)) {
                    div.style.display = null;
                } else {
                    div.style.display = 'none';
                }
            });
        });
        collectionContainer.appendChild(search);

        const collectionScrollable = document.createElement('div');
        collectionScrollable.classList.add('vertical-scroll-nobar');
        collectionScrollable.style.overflow = 'scroll';
        collectionScrollable.style.flexGrow = 1;
        collectionContainer.appendChild(collectionScrollable);

        collectionScrollable.appendChild(collectionItem);

        books.items.forEach(item => {

            const rowContainer = document.createElement('div');
            rowContainer.classList.add('collection-item-holder');
            rowContainer.style.marginBottom = '10px';
            rowContainer.style.cursor = 'pointer';
            rowContainer.style.marginLeft = '5px';
            rowContainer.style.marginRight = '5px';
            rowContainer.addEventListener('click', () => loadBook(item.bid));

            const row = document.createElement('div');
            row.classList.add('collection-item-value')
            row.innerText = item.title;
            row.style.cursor = 'pointer';
            row.style.fontWeight = 'bold';
            row.classList.add('text');
            rowContainer.appendChild(row);

            const description = document.createElement('div');

            // Format date time
            const created = new Date(item.created);
            const formattedDate = lang == 'fr'
                ? created.toLocaleDateString('fr-CA', { month: 'long', year: 'numeric' })
                : created.toLocaleDateString('en-CA', { month: 'long', year: 'numeric' })

            description.innerText = formattedDate
            description.style.fontSize = '14px';
            description.classList.add('text');
            rowContainer.appendChild(description);

            collectionItem.appendChild(rowContainer);
        });

        if (g_elements.edited) {

            const editedAlert = document.createElement('div');
            editedAlert.innerText = translationsbe['warningBookModified'][lang];
            editedAlert.style.backgroundColor = '#D87700';
            editedAlert.style.borderRadius = '5px';
            editedAlert.style.color = 'white';
            editedAlert.style.marginTop = '10px';
            editedAlert.style.padding = '5px';
            collectionContainer.appendChild(editedAlert);
        }

        bookList.appendChild(collectionContainer);

        const modal = document.getElementById('openBookModal');
        modal.style.display = 'block';
    }
}


// ----------------------------------------------------------
// Hide/Cancel the load-book popup
// ----------------------------------------------------------
async function hideLoadBookModal() {

    const modal = document.getElementById('openBookModal');
    modal.style.display = 'none';
}


// ----------------------------------------------------------
// The user has changed the current title.
// ----------------------------------------------------------
async function partTitleTextChange(input) {

    if (currentSectionIndex != null && currentChapterIndex != null) {

        if (currentSectionIndex == bookSectionIndex_Cover)
            book.title = input.value;
        else
            book.sections[currentSectionIndex].chapters[currentChapterIndex].title = input.value;

        markEditorModified();
    }
}


// ----------------------------------------------------------
// Store the displayed book on the remote service.
// ----------------------------------------------------------
async function saveCurrentBook() {

    if (currentSectionIndex != null && currentChapterIndex != null && easyMDE != null) {

        if (currentSectionIndex == bookSectionIndex_Cover) {

            book.summary = easyMDE.codemirror.getValue();

        } else if (currentChapterIndex == bookChapterIndex_Quiz) {

            // Nothing to do because the information is synchronized as actions are performed.

        } else {

            book.sections[currentSectionIndex].chapters[currentChapterIndex].content = easyMDE.codemirror.getValue();
        }

        if (isCurrentViewValid(true) == true)
            saveBook();
        else
            warnBookIsInvalid();
    }
}


// ----------------------------------------------------------
// Ensure all relevant data policies are enforced for the 
// current editing view.
// ----------------------------------------------------------
function isCurrentViewValid(isSaving = false) {

    if (currentSectionIndex == null || currentChapterIndex == null)
        return null;


    const titleInput = document.getElementById('partTitleText');
    const content = easyMDE.codemirror.getValue();

    if (isSaving) {

        let smin = profile.modelPolicies.book.sections.count.minimum;
        let smax = profile.modelPolicies.book.sections.count.maximum;
        let sectionCount = book.sections.length - 2 /* substract introduction and conclusion sections */

        if (sectionCount < smin || sectionCount > smax) {

            statusbarFromId('sectionCountViolation', 'error', null,
                [{ key: '{min}', value: smin }, { key: '{max}', value: smax }]);
            return false;
        }
    }

    if (currentSectionIndex == bookSectionIndex_Cover) {

        // Book Title
        let tmin = profile.modelPolicies.book.titleLength.minimum;
        let tmax = profile.modelPolicies.book.titleLength.maximum;

        if (titleInput.value.length < tmin || titleInput.value.length > tmax) {

            statusbarFromId('bookTitleLengthViolation', 'error', null,
                [{ key: '{min}', value: tmin }, { key: '{max}', value: tmax }]);
            return false;
        }

        // Book Summary
        let smin = profile.modelPolicies.book.summaryLength.minimum;
        let smax = profile.modelPolicies.book.summaryLength.maximum;

        if (content.length < smin || content.length > smax) {

            statusbarFromId('bookSummaryLengthViolation', 'error', null,
                [{ key: '{min}', value: smin }, { key: '{max}', value: smax }]);
            return false;
        }


        // Book's tags
        let tagmin = profile.modelPolicies.book.tags.count.minimum;
        let tagmax = profile.modelPolicies.book.tags.count.maximum;

        if (book.tags.length < tagmin || book.tags.length > tagmax) {

            statusbarFromId('tagsCountViolation', 'error', null,
                [{ key: '{min}', value: tagmin }, { key: '{max}', value: tagmax }]);
            return false;
        }

    } else if (currentChapterIndex == bookChapterIndex_Quiz) {

        // Validate the data policy for each quiz question.
        for (iq = 0; iq < book.sections[currentSectionIndex].quiz.questions.length; iq++) {
            const quizError = validQuizQuestionPolicy(iq);
            if (quizError != null) {
                statusbarFromId('quizInvalidFixFirst', 'error', quizError);
                return false;
            }
        }

    } else {

        // Chapter Title
        let tmin = profile.modelPolicies.book.chapters.titleLength.minimum;
        let tmax = profile.modelPolicies.book.chapters.titleLength.maximum;

        if (titleInput.value.length < tmin || titleInput.value.length > tmax) {

            statusbarFromId('chapterTitleLengthViolation', 'error', null,
                [{ key: '{min}', value: tmin }, { key: '{max}', value: tmax }]);
            return false;
        }

        // Chapter Content
        let smin = profile.modelPolicies.book.chapters.contentLength.minimum;
        let smax = profile.modelPolicies.book.chapters.contentLength.maximum;

        if (content.length < smin || content.length > smax) {

            statusbarFromId('chapterContentLengthViolation', 'error', null,
                [{ key: '{min}', value: smin }, { key: '{max}', value: smax }]);
            return false;
        }
    }

    return true;
}


// ----------------------------------------------------------
// Update the written text in the book object based on the current view.
// ----------------------------------------------------------
async function updateWrittenText(transaction) {

    function reportError() {
        statusbarFromId('writerScopeMismatch', 'error', null, [{ key: '%SCOPE%', value: transaction.scope }]);
    }

    if (transaction.scope == 'Summary') {

        // Double-check that the summary represents the current view.
        if (currentSectionIndex !== bookSectionIndex_Cover) {
            reportError();
            return;
        }

        if (transaction.writtenTitle?.length > 0) {
            const title = document.getElementById('partTitleText');
            title.value = transaction.writtenTitle;
            partTitleTextChange(title);
        }

        if (transaction.writtenTags?.length > 0) {
            book.tags = transaction.writtenTags;
            refreshViewTags();
            markEditorModified();
        }

        if (transaction.writtenContent?.length > 0)
            editor.value(transaction.writtenContent);

    } else if (transaction.scope == 'Introduction') {

        // Double-check that the summary represents the current view.
        if (currentSectionIndex !== 0) {
            reportError();
            return;
        }

        if (transaction.writtenContent?.length > 0)
            editor.value(transaction.writtenContent);

    } else if (transaction.scope == 'Conclusion') {

        // Double-check that the summary represents the current view.
        if (currentSectionIndex !== book.sections.length - 1) {
            reportError();
            return;
        }

        if (transaction.writtenContent?.length > 0)
            editor.value(transaction.writtenContent);

    } else if (transaction.scope == 'Chapter') {

        // Double-check that the summary represents the current view.
        if (currentSectionIndex === bookSectionIndex_Cover ||
            currentSectionIndex === 0 ||
            currentSectionIndex === book.sections.length - 1) {
            reportError();
            return;
        }

        if (transaction.writtenTitle?.length > 0) {
            const title = document.getElementById('partTitleText');
            title.value = transaction.writtenTitle;
            partTitleTextChange(title);
        }

        if (transaction.writtenContent?.length > 0)
            editor.value(transaction.writtenContent);

        if (transaction.writtenExternalReferences?.length > 0) {
            book.sections[currentSectionIndex].chapters[currentChapterIndex].externalReferences = transaction.writtenExternalReferences;
            refreshViewExternalRefs();
        }
    }
}


// ----------------------------------------------------------
// Prompt the user to choose an image, download it, and
// verify it’s a valid image file.
// ----------------------------------------------------------
var isUploadingImage = false;
async function importImage() {

    // Prevent a second click while a file is already uploading
    if (isUploadingImage == true)
        return;

    try {

        const selectedFile = await pickLocalFileUrl({
            accept: 'image/jpeg,image/png,image/gif,image/bmp,image/webp'
        });

        if (!isSupportedImageFile(selectedFile)) {
            statusbarFromId('unsupportedImageFormat', 'error');
            return;
        }

        const { url } = selectedFile;

        const localUrl = await downloadAndResizeImage(url, { maxSize: 700 });

        document.getElementById('imageViewHolder').src = localUrl.url;
        document.getElementById('imageView').setAttribute('data-has-image', 'yes');
        zoomImage('in');
        const imgRes = await fetch(localUrl.url);
        const imgBlob = await imgRes.blob();

        isUploadingImage = true;
        await asyncUploadImage(currentSectionIndex, currentChapterIndex, imgBlob);

        markEditorModified();

    } catch (err) {

        isUploadingImage = false;
        console.warn('open-file: ' + err);

        if (err?.name !== 'AbortError') {
            statusbarFromId('importingImageFailed', 'error');
            removeImage();
        }
    }
}


// ----------------------------------------------------------
// Remove the book cover image or the chapter image.
// ----------------------------------------------------------
async function removeImage() {

    if (document.getElementById('imageView').getAttribute('data-has-image') != 'yes')
        return;

    const img = document.getElementById('imageViewHolder');

    img.src = createBase64XImageURL();
    document.getElementById('imageView').setAttribute('data-has-image', 'no');

    if (img.classList.contains('image-graphic-big-size'))
        img.classList.remove('image-graphic-big-size');

    // Book cover image
    if (currentSectionIndex == bookSectionIndex_Cover) {

        await deleteCachedImage(book.imageId);

        book.imageUrl = null;
        book.imageId = null;

    } else if (currentChapterIndex == bookChapterIndex_Quiz) {

        console.error('Invalid view to edit image');

    } else { // Chapter image

        let imageId = book.sections[currentSectionIndex].chapters[currentChapterIndex].imageId;
        await deleteCachedImage(imageId);

        book.sections[currentSectionIndex].chapters[currentChapterIndex].imageUrl = null;
        book.sections[currentSectionIndex].chapters[currentChapterIndex].imageId = null;
    }

    statusbarFromId('imageRemoved');
    markEditorModified();
    await setCache();
}


// ----------------------------------------------------------
// Toggle zoom-in | zoom-out
// ----------------------------------------------------------
async function zoomImage(force = null, useDefault = false) {

    if (useDefault == true && defaultZoomState != null)
        force = defaultZoomState;

    const img = document.getElementById('imageViewHolder');

    if (force == 'out')
        img.classList.remove('image-graphic-big-size');
    else if (force == 'in')
        img.classList.add('image-graphic-big-size');
    else
        img.classList.toggle('image-graphic-big-size');

    // Set default zoom
    const isZoommed = img.classList.contains('image-graphic-big-size');

    if (isZoommed == true)
        defaultZoomState = 'in';
    else
        defaultZoomState = 'out';
}
