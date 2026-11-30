var examgeneratedeid = null;


// --------------------------------------------------------
// After the exam was generated, display the user button 
// to be directed to the exam practice or editor.
// --------------------------------------------------------
function renderExamReady() {

    container = createUserInputsView('viewGeneratedExam');
    container.classList.add('user-input');

    const header = document.createElement('div');
    header.classList.add('view-description');

    let menuOption1 = translations['goToExamEditor'][lang];
    let menuOption2 = translations['goToExamRevision'][lang];

    header.innerText = translationsbd['generatedExamHeader'][lang]
        .replace('{option1}', menuOption1).replace('{option2}', menuOption2);

    container.appendChild(header);

    let editText = translationsbd['editAction'][lang];
    let editorUrl = `/exameditor.html?eid=${examgeneratedeid}`;
    appendCircledModuleLink(container, editorUrl, 'images/menu/exam-editor.png', editText);

    let reviewText = translationsbd['reviewAction'][lang];
    let reviewUrl = `/examrevision.html?eid=${examgeneratedeid}`;
    appendCircledModuleLink(container, reviewUrl, 'images/menu/exam-revision.png', reviewText);

    return container;
}