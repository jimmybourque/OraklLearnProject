var bookgeneratedbid = null;


// --------------------------------------------------------
// After the book was generated, display the user button 
// to be directed to the book reader.
// --------------------------------------------------------
function renderBookReady() {

    container = createUserInputsView('viewGeneratedBook');
    container.classList.add('user-input');

    const header = document.createElement('div');
    header.classList.add('view-description');

    let menuOption = translations['goToBookReader'][lang];
    header.innerText = translationsbd['generatedBookHeader'][lang].replace('{option}', menuOption);
    container.appendChild(header);

    let text = translationsbd['editBookAction'][lang];
    let editorUrl = `/bookeditor.html?bid=${bookgeneratedbid}`;
    appendCircledModuleLink(container, editorUrl, 'images/menu/book-editor.png', text);

    text = translationsbd['readBookAction'][lang];
    editorUrl = `/bookreader.html?bid=${bookgeneratedbid}`;
    appendCircledModuleLink(container, editorUrl, 'images/menu/book-reader.png', text);
           
    return container;
}