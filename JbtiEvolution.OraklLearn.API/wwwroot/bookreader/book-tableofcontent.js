// ----------------------------------------------------------
// Adds the audio icon at the left of the chapter line of
// the table of content. The audio file contains only the
// chapter content.
// ----------------------------------------------------------
function addTocChapterAudioIcon(index) {

    const container = document.createElement('div');
    container.classList.add('audio-enabled');

    img = document.createElement('img');
    img.classList.add('icon');
    img.src = '../images/icons8/id-2795-size-18-color-000000-68e3e05b.png';
    img.alt = translationsbr['play'][lang];
    img.id = `playChapterI${index}`;
    img.setAttribute('data-dataaudio', `audioChapter${index}`);
    img.setAttribute('data-indeximg', `playChapterC${index}`);
    img.addEventListener('click', (event) => event.stopPropagation());

    container.appendChild(img);
    return container;
}


// ----------------------------------------------------------
// Adds the chapter audio player control for the chapter.
// The audio file contains only the related chapter content.
// ----------------------------------------------------------
function addTocChapterAudioPlayer(index, url) {

    audio = document.createElement('audio');
    audio.id = `audioChapter${index}`;
    audio.src = url;
    return audio;
}


// ----------------------------------------------------------
// Adds the table of content item with the title and a link 
// to navigate to the detailed content.
// ----------------------------------------------------------
function addTocTitleText(prefix, index, title) {

    const link = document.createElement('a');
    link.href = `#${prefix}${index}`;

    const text = document.createElement('div')
    text.classList.add('text');
    text.innerText = title;
    text.addEventListener('click', (e) => {
        e.stopPropagation();
        toggleLeftMainMenu(e);
    });

    link.appendChild(text);
    return link;
}


// ----------------------------------------------------------
// Adds the chapter item to the table of contents, including 
// the play icon and a link to navigate to the content.
// ----------------------------------------------------------
function addTocChapterItem(index, title, audioUrl, isChapter) {

    const ilElement = document.createElement('il');

    const container = document.createElement('div');
    container.classList.add('container');
    container.style.minHeight = '30px';

    if (isChapter)
        container.style.marginTop = '5px';
    else {
        container.style.marginTop = '20px';
        container.style.fontWeight = 'bold';
        container.style.fontStyle = 'italic';
    }

    container.style.marginBottom = '5px';

    ilElement.appendChild(container);

    // If audio is available
    if (audioUrl != null)
        container.appendChild(addTocChapterAudioIcon(index));

    titleDiv = document.createElement('div');
    titleDiv.classList.add('container');
    titleDiv.classList.add('text');
    titleDiv.style.paddingTop = '5px';
    container.appendChild(titleDiv);

    // No chapter-index for introduction and conclusion
    if (isChapter) {
        const number = document.createElement('div');
        number.innerText = index + '. ';
        number.style.marginRight = '5px';
        titleDiv.appendChild(number);
    }

    titleDiv.appendChild(addTocTitleText('chapter', index, title));

    if (audioUrl != null)
        container.appendChild(addTocChapterAudioPlayer(index, audioUrl));

    return ilElement;
}


// ----------------------------------------------------------
// Adds the end-of-section quiz. The questions relate to all 
// chapters included in the section.
// ----------------------------------------------------------
function addTocSectionQuiz(section) {

    const ilElement = document.createElement('il');

    const container = document.createElement('div');
    container.classList.add('container');
    container.style.minHeight = '30px';
    container.style.marginTop = '5px';
    container.style.fontStyle = 'italic';
    container.style.marginBottom = '5px';

    ilElement.appendChild(container);

    titleDiv = document.createElement('div');
    titleDiv.classList.add('container');
    titleDiv.classList.add('text');
    container.appendChild(titleDiv);

    titleDiv.appendChild(addTocTitleText('chapterQ', section.index + 1,
        translationsbr['quizKnowledgeReview'][lang]));

    return ilElement;
}


// ----------------------------------------------------------
// Adds the chapter item to the table of contents, including
// the play icon and a link to navigate to the content.
// ----------------------------------------------------------
function addSectionItem(title) {

    const container = document.createElement('div');
    container.classList.add('section');

    const text = document.createElement('div');
    text.classList.add('text');
    text.style.fontWeight = 'bold';
    text.innerText = title;
    container.appendChild(text);

    return container;
}


// ----------------------------------------------------------
// Adds the table of contents title.
// ----------------------------------------------------------
function addTocTitle(parentContainer, title) {

    const container = document.createElement('div');
    container.id = 'index';
    parentContainer.appendChild(container);

    const textDiv = document.createElement('div');
    textDiv.classList.add('text');
    textDiv.innerText = title;
    textDiv.style.fontSize = '18px';
    parentContainer.appendChild(textDiv);
}


// ----------------------------------------------------------
// Creates the table of contents for the book.
// The book includes sections, chapters, and audio.
// ----------------------------------------------------------
function createTableOfContent() {

    const container = document.createElement('div');
    container.classList.add('toc');
    container.style.marginLeft = '-7px';
    container.style.width = '85%';
    container.style.padding = '5px';
    container.style.fontSize = '14px';

    const nav = document.createElement('div');
    nav.style.marginLeft = '10px';
    addTocTitle(nav, translationsbr['tableOfContent'][lang]);
    container.appendChild(nav);

    const tableOfContent = document.createElement('ul');
    tableOfContent.style.margin = '0px';
    tableOfContent.style.marginLeft = '10px';
    container.appendChild(tableOfContent);

    book.sections.forEach((section, sectionIndex) => {

        let isChapter = sectionIndex != 0 && sectionIndex != book.sections.length - 1;

        if (isChapter)
            tableOfContent.appendChild(addSectionItem(section.title));

        section.chapters.forEach(chapter => {
            const row = addTocChapterItem(chapter.index, chapter.title, chapter?.audioUrl, isChapter);
            tableOfContent.appendChild(row);
        });

        if (section.quiz != null)
            tableOfContent.appendChild(addTocSectionQuiz(section));
    });

    return container;
}