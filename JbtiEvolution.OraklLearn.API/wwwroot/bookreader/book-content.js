// ----------------------------------------------------------
// Adds the contextual book image or a generic image.
// ----------------------------------------------------------
function addBookImage(bookRootContainer) {

    const img = document.createElement('img');

    if (book.imageUrl != null)
        img.src = book.imageUrl;
    else
        img.src = 'https://orakllearn.blob.core.windows.net/book/common/images/front-book-magicbox.png';

    img.style.marginBottom = '20px';
    img.classList.add('img');
    img.classList.add('image-header');
    img.alt = translationsbr['bookImage'][lang];
    bookRootContainer.appendChild(img);

    bookRootContainer.appendChild(document.createElement('br'));
}


// ----------------------------------------------------------
// Adds the book title at the top of the page
// ----------------------------------------------------------
function addBookTitle(bookRootContainer) {

    const title = document.createElement('div');
    title.classList.add('shadow-text');
    title.classList.add('text');
    title.classList.add('custom-h1');
    title.innerText = book.title;
    bookRootContainer.appendChild(title);

    bookRootContainer.appendChild(document.createElement('p'));
}


// ----------------------------------------------------------
// Adds the zoom buttons (-/+) at the top of the page.
// ----------------------------------------------------------
function addBookZoomButtons(container) {

    const decrease = document.createElement('button');
    decrease.classList.add('zoom-icon-button');
    decrease.classList.add('small-a');
    decrease.addEventListener('click', () => decreaseFontSize());
    decrease.innerText = 'A-';
    decrease.style.marginLeft = '10px';
    container.appendChild(decrease);

    const increase = document.createElement('button');
    increase.classList.add('zoom-icon-button');
    increase.classList.add('large-a');
    increase.style.marginLeft = '2px';
    increase.addEventListener('click', () => increaseFontSize());
    increase.innerText = 'A+';
    container.appendChild(increase);
}


// ----------------------------------------------------------
// Adds the book reading time in minutes.
// ----------------------------------------------------------
function addBookReadingTime(container) {

    time = document.createElement('div');
    time.classList.add('text');
    time.innerText = timeToString(book.readingTime);
    container.appendChild(time);
}


// ----------------------------------------------------------
// Adds tags related to the book content.
// ----------------------------------------------------------
function addBookTags(bookRootContainer) {

    const container = document.createElement('div');
    container.classList.add('text');
    container.style.fontWeight = 'bold';

    book.tags.forEach((tag, index) => {

        const dash = document.createElement('span');
        dash.innerText = ' #';
        container.appendChild(dash);

        const tagDiv = document.createElement('span');
        tagDiv.id = `hashtag${index}`;
        tagDiv.innerText = tag;
        container.appendChild(tagDiv);
    });

    bookRootContainer.appendChild(container);
}


// ----------------------------------------------------------
// Adds the section content, including icon and text.
// ----------------------------------------------------------
function addSectionContent(section) {

    const container = document.createElement('div');
    container.id = `section${section.index}`;
    container.classList.add('section');

    const text = document.createElement('div');
    text.classList.add('custom-h3');
    text.classList.add('text');
    text.innerText = section.title;
    text.style.fontSize = '22px';
    container.appendChild(text);

    return container;
}


// ----------------------------------------------------------
// Adds the chapter content, including icon and reference to 
// the chapter audio file.
// ----------------------------------------------------------
function addChapterContentHeaderAudio(container, chapter) {

    audioDiv = document.createElement('div');
    audioDiv.classList.add('audio-enabled');
    container.appendChild(audioDiv);

    audioImage = document.createElement('img');
    audioImage.classList.add('icon');
    audioImage.src = 'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAABgAAAAYCAMAAADXqc3KAAAAA3NCSVQICAjb4U/gAAAACXBIWXMAAACvAAAArwErsBW5AAAAGXRFWHRTb2Z0d2FyZQB3d3cuaW5rc2NhcGUub3Jnm+48GgAAAGlQTFRF////AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAtnayigAAACJ0Uk5TAAQFBggNFxgvMTNDTk9ZanZ9gZaZna60xMzP2+Dm8vn6/rzZ8ucAAACvSURBVCjPdZLLFoIwDEQvVQTEijwEqSBt/v8jXQCCHjO7zs1J20lgVmKrbhy7yibsFZVepr5p+kl8GW1+6kKdGQCT1cGlq1/4Id+q8sEXS71v433fuPUpQOSGLx/iwUVAGXJ+lIcSEl8DYK47UvsEKxkAR3mcPyATSzWZBUi4nxZgpoquZwUir9thPvUdY7MDIs8LAM2oA7WVern6XPWDaiR6iGrs+qD00erL8G993jIkEu2qERIAAAAAAElFTkSuQmCC';
    audioImage.alt = 'Play';
    audioImage.setAttribute('data-dataaudio', `audioChapter${chapter.index}`);
    audioImage.setAttribute('data-indeximg', `playChapterI${chapter.index}`);
    audioImage.id = `playChapterC${chapter.index}`;
    audioDiv.appendChild(audioImage);
}


// ----------------------------------------------------------
// Adds the chapter header information, including an audio 
// reference if there is an audio file.
// ----------------------------------------------------------
function addChapterContentHeader(chapter, isChapter) {

    const container = document.createElement('div');
    container.classList.add('header-chapter');

    const headerContainer = document.createElement('div');
    headerContainer.classList.add('custom-h3');
    headerContainer.classList.add('container');
    headerContainer.classList.add('header-chapter-margin');
    container.appendChild(headerContainer);

    if (book.audioUrl != null)
        addChapterContentHeaderAudio(headerContainer, chapter);

    const text = document.createElement('div');
    text.classList.add('text-container');
    text.classList.add('shadow-text');
    text.classList.add('text');
    text.classList.add('text-middle');

    // No chapter-index for introduction and conclusion
    if (isChapter)
        text.innerText = `${chapter.index}. `;

    text.innerText = text.innerText + `${chapter.title} `;
    headerContainer.appendChild(text);

    return container;
}


// ----------------------------------------------------------
// Adds the quiz header
// ----------------------------------------------------------
function addQuizHeader() {

    const container = document.createElement('div');
    container.classList.add('header-chapter');

    const title = document.createElement('div');
    title.innerText = translationsbr['quizKnowledgeReview'][lang];
    title.style.fontSize = '16px';
    title.classList.add('text');
    title.classList.add('custom-h2');
    title.classList.add('container');
    title.classList.add('header-chapter-margin');
    title.style.fontWeight = 'bold';
    title.style.marginBottom = '20px';
    container.appendChild(title);

    return container;
}


// ----------------------------------------------------------
// Adds the section quiz at the end of the section content.
// ----------------------------------------------------------
function addQuiz(quiz, sectionIndex) {

    const margedContainer = document.createElement('div');
    margedContainer.id = `chapterQ${sectionIndex}`;
    margedContainer.style.paddingTop = '10px';

    const container = document.createElement('div');
    container.classList.add('chapter');
    margedContainer.appendChild(container);

    container.appendChild(addQuizHeader());


    // Content text
    const contentArea = document.createElement('div');
    contentArea.style.marginLeft = '8px';
    container.appendChild(contentArea);


    // Add funny tip that's important to review
    const tipContainer = document.createElement('div');
    tipContainer.classList.add('container')
    tipContainer.style.display = 'grid';
    tipContainer.style.gridAutoFlow = 'column';
    tipContainer.style.alignItems = 'start';
    contentArea.appendChild(tipContainer);

    const img = document.createElement('img');
    img.src = '../images/icons8/id-52210-size-40-color-bbbbbb-9bee8761.png';
    tipContainer.appendChild(img);

    const tip = document.createElement('div');
    tip.classList.add('text');
    tip.style.color = '#777';
    tip.style.fontSize = '18px';
    tip.style.fontStyle = 'italic';
    tip.style.marginBottom = '20px';
    tip.style.marginLeft = '10px';
    let randomIndex = getRandomValue(translationsbr['knowledgeTips'].length);
    tip.innerText = '"' + translationsbr['knowledgeTips'][randomIndex][lang] + '"';
    tipContainer.appendChild(tip);


    // Reviewing part
    const note = document.createElement('span');
    note.classList.add('text');
    note.innerText = translationsbr['takeTimeToReview'][lang];
    note.style.fontSize = '18px';
    contentArea.appendChild(note);


    // Chapter content
    const contentContainer = document.createElement('div');
    contentContainer.classList.add('chapter-text');
    contentContainer.style.marginTop = '10px';
    contentArea.appendChild(contentContainer);

    const contentText = document.createElement('div');
    contentText.classList.add('text');
    contentText.style.marginBottom = '0px';
    contentContainer.appendChild(contentText);

    quiz.questions.forEach((question, questionIndex) => {

        const questionContainer = document.createElement('div');
        questionContainer.classList.add('question-container');
        questionContainer.style.marginRight = '8px';
        contentText.appendChild(questionContainer);

        const qDiv = document.createElement('div');
        qDiv.classList.add('question');
        qDiv.classList.add('text');
        qDiv.innerText = question.text;
        questionContainer.appendChild(qDiv);

        question.answers.forEach((option, optionIndex) => {

            const input = document.createElement('input');
            input.type = 'radio';
            input.id = `quiz-section${sectionIndex}question${questionIndex}-option${optionIndex}`;
            input.name = `s${sectionIndex}q${questionIndex}-a${optionIndex}`;
            input.value = option.isRight;

            const text = document.createElement('span');
            text.innerText = option.text;
            text.style.marginLeft = '10px';
            text.style.fontWeight = 'normal';

            const label = document.createElement('label');
            label.classList.add('question-option');
            label.appendChild(input);
            label.appendChild(text);

            questionContainer.appendChild(label);
        });
    });

    return margedContainer;
}


// ----------------------------------------------------------
// Adds external sources used or related to the chapter content.
// ----------------------------------------------------------
function addChapterContentSources(container, chapter) {

    const icon = document.createElement('div');
    icon.classList.add('expand-icon');
    icon.addEventListener('click', () => toggleExpand(icon));
    container.appendChild(icon);

    const additionalContent = document.createElement('div');
    additionalContent.classList.add('additional-content');
    container.appendChild(additionalContent);
    
    const list = document.createElement('div');
    list.classList.add('external-references-list');
    list.style.backgroundColor = '#eee';
    list.style.borderRadius = '10px';
    list.style.padding = '10px';
    additionalContent.appendChild(list);

    const header = document.createElement('div');
    header.innerText = translationsbr['externalSource'][lang];
    header.classList.add('external-reference-header');
    list.appendChild(header);

    chapter.externalReferences.forEach((ref, refIndex) => {

        const div = document.createElement('div');
        div.innerText = (refIndex + 1) + '. ' + referenceToString(ref);
        list.appendChild(div);
    });
}


// ----------------------------------------------------------
// Appends the chapter image at the beginning of the chapter.
// ----------------------------------------------------------
function addChapterContentImage(chapter) {

    const container = document.createElement('div');
    container.style.width = '100%';

    const img = document.createElement('img');

    img.src = chapter.imageUrl;
    img.style.marginBottom = '20px';
    img.classList.add('img');
    img.classList.add('image-header');

    img.alt = translationsbr['bookImage'][lang];
    container.appendChild(img);

    return container;
}


// ----------------------------------------------------------
// Appends the content of the chapter
// ----------------------------------------------------------
function addChapterContent(chapter, isChapter) {

    const margedContainer = document.createElement('div');
    margedContainer.id = `chapter${chapter.index}`;
    margedContainer.style.paddingTop = '10px';

    const container = document.createElement('div');
    container.classList.add('chapter');
    margedContainer.appendChild(container);

    container.appendChild(addChapterContentHeader(chapter, isChapter));

    // Reading time
    const time = document.createElement('div');
    time.classList.add('text');
    time.style.backgroundColor = 'transparent';
    time.style.width = '100%';
    time.style.paddingLeft = '8px';
    time.style.paddingTop = '5px';
    time.innerText = timeToString(chapter.readingTime) + ' de lecture';
    container.appendChild(time);


    container.appendChild(document.createElement('p'));

    const contentArea = document.createElement('div');
    contentArea.style.margin = '8px';
    container.appendChild(contentArea);


    contentArea.appendChild(document.createElement('p'));

    if (chapter.imageUrl != null)
        contentArea.appendChild(addChapterContentImage(chapter));


    // Chapter content
    const contentContainer = document.createElement('div');
    contentContainer.classList.add('chapter-text');
    contentArea.appendChild(contentContainer);


    const contentText = document.createElement('div');
    contentText.classList.add('text');
    contentText.dataset.audioSyncRoot = 'true';
    contentText.style.marginBottom = '0px';
    const htmlContent = formatHtmlAcronyms(marked.parse(chapter.content));
    appendSanitizedHtml(contentText, htmlContent);
    contentContainer.appendChild(contentText);


    // External references (souces)
    if (chapter.externalReferences?.length > 0)
        addChapterContentSources(contentContainer, chapter);

    return margedContainer;
}


// ----------------------------------------------------------
// Creates the visual for the book content, including 
// sections, chapters, quizzes, references, etc.
// ----------------------------------------------------------
function createContents() {

    const container = document.createElement('div');

    book.sections.forEach((section, sectionIndex) => {

        let isChapter = sectionIndex != 0 && sectionIndex != book.sections.length - 1;

        if (isChapter)
            container.appendChild(addSectionContent(section));

        section.chapters.forEach(chapter => container.appendChild(addChapterContent(chapter, isChapter)));

        if (section.quiz != null)
            container.appendChild(addQuiz(section.quiz, sectionIndex + 1));

        // Endding of table of content
        const endToc = document.createElement('div');
        endToc.innerText = '○ ○ ○';
        endToc.style.fontSize = '30px';
        endToc.style.marginBottom = '35px';
        endToc.style.marginTop = '35px';
        endToc.style.textAlign = 'center';
        container.appendChild(endToc);
    });

    return container;
}


// ----------------------------------------------------------
// Format all acronyms so that a hint (definition) is
// displayed when the cursor hovers over the acronym.
// ----------------------------------------------------------
function formatHtmlAcronyms(content) {

    function SimpleText(str) {
        // Lowercase, remove whitespace and punctuation.
        return str.toLowerCase().replace(/[\s\W_]+/g, '');
    }

    const _knownAcronyms = new Set();

    const acronymRegex = /(\[\[acr def=)(.*?)(\]\])(.*?)(\[\[\/acr]])/g;

    return content.replace(acronymRegex, (match, p1, definition, p3, code, p5) => {

        const key = SimpleText(code);

        if (key === SimpleText(definition))
            return code;

        if (_knownAcronyms.has(key))
            return code;

        _knownAcronyms.add(key);

        const span = `<span class="acronymtooltip">%CODE%<span class="acronymtooltiptext">%HINT%</span></span>`;
        return span.replace("%CODE%", code).replace("%HINT%", definition);
    });
}
