// ----------------------------------------------------------
// Load data after all files are loaded
// ----------------------------------------------------------
window.addEventListener("load", function () {

    (async () => {

        switchLanguage();
        buildTopMenu('examrevision');

        document.getElementById('welcomeMessage1').innerText = translationel['welcomeMessage1'][lang];
        document.getElementById('welcomeMessage2').innerText = translationel['welcomeMessage2'][lang];

        const collBtn = document.getElementById('btnShowCollection');
        collBtn.innerText = translationel['showCollection'][lang];

        const projBtn = document.getElementById('btnShowProjects');
        projBtn.innerText = translationel['showProjects'][lang];

        collBtn.style.display = 'block';
        projBtn.style.display = 'block';

        await loadUserProfile();
        await renderExamsCollection();
        await renderProjectsCollection();
        await autoStartProjectSessionFromUrl();
    })();
});


// ----------------------------------------------------------
// Press the ESCAPE key to close any visible menu.
// ----------------------------------------------------------
document.addEventListener('keydown', function (event) {

    if (event.key === 'Escape') {
        hideLeftMenu(event);
        hideRightMenu(event);
    }
});


// ----------------------------------------------------------
// Display the user's exam collection.
// ----------------------------------------------------------
async function renderExamsCollection() {

    if (!await loadExamsCollection()) {
        alert('loadExamsCollection failed')
        return;
    }

    function normalizeString(str) {
        return str.normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase();
    }

    const collectionContainer = document.createElement('div');
    collectionContainer.classList.add('collection-Container');
    collectionContainer.style.paddingBottom = '30px';
    collectionContainer.style.boxSizing = 'border-box';

    const header = document.createElement('div');
    header.classList.add('no-select');
    header.innerText = translationel['examCollection'][lang];
    header.style.marginBottom = '20px';
    header.style.fontSize = '22px';
    header.classList.add('text');
    header.style.flexShrink = 0;
    collectionContainer.appendChild(header);

    const collectionItem = document.createElement('div');

    // Add search bar
    const searchLabel = document.createElement('div');
    searchLabel.classList.add('no-select');
    searchLabel.classList.add('collection-input-label');
    searchLabel.innerText = translationel['filter'][lang];
    searchLabel.classList.add('text');
    searchLabel.autocomplete = 'off'
    collectionContainer.appendChild(searchLabel);

    const search = document.createElement('input');
    search.classList.add('collection-input-text');
    search.id = 'collection-search-right';
    search.type = 'text';
    search.autocomplete = 'off'
    search.addEventListener('click', (e) => e.stopPropagation());
    search.addEventListener('input', () => {
        let searchValue = normalizeString(search.value);
        let innerDivs = collectionItem.querySelectorAll(".collection-item-holder");

        innerDivs.forEach(div => {

            let checked = div.querySelector('input[type="checkbox"]').checked == true;
            let title = div.querySelector('.collection-item-value').innerText;

            if (checked || normalizeString(title).includes(searchValue)) {
                div.style.display = 'flex';
            } else {
                div.style.display = 'none';
            }
        });
    });
    collectionContainer.appendChild(search);

    const collectionScrollable = document.createElement('div');
    collectionScrollable.classList.add('right-main-menu-vertical-scroll');
    collectionScrollable.style.overflow = 'scroll';
    collectionScrollable.style.flexGrow = 1;
    collectionContainer.appendChild(collectionScrollable);

    collectionScrollable.appendChild(collectionItem);

    appendExamsToCollection(collectionItem);

    const line = document.createElement('div');
    line.style.height = '1px';
    line.style.backgroundColor = '#ddd';
    collectionContainer.appendChild(line);

    await appendCreateProject(collectionContainer, collectionScrollable);


    if (collection.items.length == 0) {

        const emptyContainer = document.createElement('div');
        collectionItem.appendChild(emptyContainer);

        let text = translationel['generateExamAction'][lang];
        appendCircledModuleLink(emptyContainer, '/generator.html?p=examgen', 'images/menu/exam-generator.png', text);
    }


    const menu = document.getElementById('right-main-menu');
    menu.innerHTML = '';
    menu.appendChild(collectionContainer);
}


// ----------------------------------------------------------
// Notify the user about an event related to the project.
// ----------------------------------------------------------
let clearLastExamMenuMessageId = 0;
function showExamMenuMessage(text) {

    const statusbar = document.getElementById('exam-menu-statusbar');
    statusbar.innerText = text;

    function clearExamMenuMessage() {

        clearInterval(clearLastExamMenuMessageId);
        clearLastExamMenuMessageId = 0;

        statusbar.style.backgroundColor = 'transparent';
        statusbar.innerText = '';
    }

    statusbar.style.backgroundColor = 'darkorange';

    // Disapear error message after 5 seconds
    // > Resets any pending previous error message delay
    //   This is to ensure that the timer will start from 0s
    if (clearLastExamMenuMessageId != 0)
        clearInterval(clearLastExamMenuMessageId);

    clearLastExamMenuMessageId = setInterval(clearExamMenuMessage, 5000);
}


// ----------------------------------------------------------
// Display the user's revision projects collection.
// ----------------------------------------------------------
async function renderProjectsCollection() {

    if (!await loadProjectsCollection()) {
        alert('loadProjectsCollection failed')
        return;
    }

    function normalizeString(str) {
        return str.normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase();
    }

    const collectionContainer = document.createElement('div');
    collectionContainer.classList.add('collection-Container');

    const header = document.createElement('div');
    header.classList.add('no-select');
    header.innerText = translationel['projectCollection'][lang];
    header.style.marginBottom = '20px';
    header.style.fontSize = '22px';
    header.classList.add('text');
    header.style.flexShrink = 0;
    collectionContainer.appendChild(header);

    const collectionItem = document.createElement('div');

    // Add search bar
    const searchLabel = document.createElement('div');
    searchLabel.classList.add('no-select');
    searchLabel.classList.add('collection-input-label');
    searchLabel.innerText = translationel['filter'][lang];
    searchLabel.classList.add('text');
    collectionContainer.appendChild(searchLabel);

    const search = document.createElement('input');
    search.classList.add('collection-input-text');
    search.id = 'collection-search-left';
    search.type = 'text';
    search.autocomplete = 'off';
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
    collectionScrollable.classList.add('left-main-menu-vertical-scroll');
    collectionScrollable.style.overflow = 'scroll';
    collectionScrollable.style.flexGrow = 1;
    collectionContainer.appendChild(collectionScrollable);

    collectionScrollable.appendChild(collectionItem);

    renderProjectCollectionItem(collectionItem);

    const menu = document.getElementById('left-main-menu');
    menu.innerHTML = '';
    menu.appendChild(collectionContainer);
}


// ----------------------------------------------------------
// Start or continue a project session when a bid is supplied
// in the page URL.
// ----------------------------------------------------------
async function autoStartProjectSessionFromUrl() {

    const bid = new URLSearchParams(window.location.search).get("bid");
    if (!bid) {
        return;
    }

    const normalizedBid = normalizeRevisionIdentifier(bid);
    const project = findRevisionProjectByBid(normalizedBid);

    if (!project) {
        showRevisionStartupMessage(translationel['autoSessionProjectNotFound'][lang]);
        return;
    }

    const activeSession = project.sessions.find(session => session.isActive === true);
    if (!activeSession && !await createProjectSession(project.id)) {
        showRevisionStartupMessage(translationel['autoSessionStartFailed'][lang]);
        return;
    }

    hideAutoStartSideMenus();
    await playSession(project);
}


function normalizeRevisionIdentifier(value) {

    return String(value || '').trim().toLowerCase();
}


function findRevisionProjectByBid(normalizedBid) {

    if (!normalizedBid || !projects?.items) {
        return null;
    }

    return projects.items.find(project => Array.isArray(project.exams)
        && project.exams.some(exam =>
            normalizeRevisionIdentifier(exam.bid) === normalizedBid
            || normalizeRevisionIdentifier(exam.eid) === normalizedBid));
}


function hideAutoStartSideMenus() {

    document.getElementById('left-main-menu')?.classList.remove('show');
    document.getElementById('right-main-menu')?.classList.remove('show');

    const leftButton = document.getElementById('left-main-menu-button');
    if (leftButton) {
        leftButton.style.left = '-31px';
    }

    const rightButton = document.getElementById('right-main-menu-button');
    if (rightButton) {
        rightButton.style.right = '-31px';
    }
}


function showRevisionStartupMessage(message) {

    const welcome = document.getElementById('presenter-welcome');
    if (!welcome) {
        return;
    }

    let messageElement = document.getElementById('revision-startup-message');
    if (!messageElement) {
        messageElement = document.createElement('div');
        messageElement.id = 'revision-startup-message';
        messageElement.style.backgroundColor = '#e8d39a';
        messageElement.style.border = '1px solid rgba(98, 77, 35, 0.32)';
        messageElement.style.borderRadius = '8px';
        messageElement.style.color = '#624d23';
        messageElement.style.fontSize = '16px';
        messageElement.style.fontWeight = '800';
        messageElement.style.marginTop = '12px';
        messageElement.style.maxWidth = 'min(90vw, 520px)';
        messageElement.style.padding = '8px 12px';
        messageElement.style.textAlign = 'center';
        welcome.appendChild(messageElement);
    }

    messageElement.innerText = message;
}


// ----------------------------------------------------------
// Display a user's revision project item.
// ----------------------------------------------------------
function renderProjectCollectionItem(collectionItem) {

    projects.items.forEach(item => {

        const rowContainer = document.createElement('div');
        rowContainer.classList.add('collection-item-holder');
        rowContainer.classList.add('revision-project-container');
        rowContainer.classList.add('no-select');
        rowContainer.style.marginRight = '2px';
        rowContainer.style.backgroundColor = 'rgb(0 64 133 / 6%)';


        // Header (title and delete button)
        const headerContainer = document.createElement('div');
        headerContainer.style.width = '100%';
        headerContainer.style.height = 'auto';
        headerContainer.style.marginBottom = '3px';
        headerContainer.style.position = 'relative';
        rowContainer.appendChild(headerContainer);


        const header = document.createElement('div');
        header.classList.add('collection-item-value')
        header.innerText = item.name;
        header.style.position = 'relative';
        header.style.left = '0';
        header.style.width = 'calc(100% - 28px)';
        header.style.fontWeight = 'bold';
        header.style.fontSize = '14px';
        header.classList.add('text');
        headerContainer.appendChild(header);


        // > Deletion button
        const deleteBtn = document.createElement('img');
        deleteBtn.src = '../images/icons8/id-4887-size-24-color-000000-bac9941a.png';
        deleteBtn.style.position = 'absolute';
        deleteBtn.style.right = '0px';
        deleteBtn.style.top = '0px';
        deleteBtn.style.paddingLeft = '10px';
        deleteBtn.style.paddingBottom = '10px';
        deleteBtn.addEventListener('click', async (e) => {

            e.stopPropagation();

            const delpromise = async () => {
                await deleteProject(item.id);
                collectionItem.removeChild(rowContainer);

                document.getElementById('presenter-container').style.display = 'none';
                document.getElementById('presenter-welcome').style.display = 'grid';
            }

            showGenericModal(delpromise,
                `${translationel['deleteProjectHeader'][lang]} ${header.innerText}`,
                translationel['deleteProjectText'][lang]);
        })
        headerContainer.appendChild(deleteBtn);


        // Effort level
        const effort = document.createElement('div');
        effort.style.fontSize = '11px';
        effort.innerHTML = translationel['effortLevel' + item.effortLevel][lang];
        rowContainer.appendChild(effort);


        // Creation date
        const date = document.createElement('div');

        const created = new Date(item.date);
        const formattedDate = lang == 'fr'
            ? created.toLocaleDateString('fr-CA', { month: 'long', year: 'numeric' })
            : created.toLocaleDateString('en-CA', { month: 'long', year: 'numeric' })

        date.innerText = formattedDate
        date.style.marginTop = '2px';
        date.style.fontSize = '11px';
        date.style.marginBottom = '7px';
        date.classList.add('text');
        rowContainer.appendChild(date);


        const line = document.createElement('div');
        line.style.height = '1px';
        line.style.width = '100%';
        line.style.backgroundColor = 'gray';
        rowContainer.appendChild(line);


        // Associated exams
        const examsHeader = document.createElement('div');
        examsHeader.innerText = translationel['exam'][lang]
            + (item.exams.length > 1 ? 's' : ''); // Plurial

        examsHeader.style.fontWeight = 'bold';
        examsHeader.style.marginTop = '5px';
        examsHeader.style.marginBottom = '5px';
        examsHeader.style.fontSize = '12px';
        rowContainer.appendChild(examsHeader);

        item.exams.forEach(exam => {

            const examTitle = document.createElement('div');
            examTitle.innerText = `- ${exam.title}`;
            examTitle.style.marginBottom = '3px';
            examTitle.style.fontSize = '11px';
            rowContainer.appendChild(examTitle);
        });


        rowContainer.appendChild(fillProjectSession(item));
        collectionItem.appendChild(rowContainer);
    });
}


// ------------------------------------------------------
// Append the project to the list (including button, history, etc.)
// ------------------------------------------------------
function fillProjectSession(project) {

    const container = document.createElement('div');
    container.style.display = 'inline-block';
    container.style.maxWidth = 'max-content';
    container.style.width = 'max-content';

    // Containers for buttons and history
    const buttonsContainer = document.createElement('div');
    buttonsContainer.id = 'buttons-container';
    container.appendChild(buttonsContainer);

    const historyContainer = document.createElement('div');
    historyContainer.id = 'history-container';
    historyContainer.style.display = 'flex';
    historyContainer.style.flexDirection = 'row';
    container.appendChild(historyContainer);

    const historyContainerLeft = document.createElement('div');
    historyContainer.appendChild(historyContainerLeft);

    const historyContainerRight = document.createElement('div');
    historyContainer.appendChild(historyContainerRight);


    // Render the data
    let activeSession = project.sessions.find(session => session.isActive === true);
    renderActiveOrCreateSession(project, activeSession, buttonsContainer, historyContainerLeft, true);

    if (activeSession != null)
        renderTerminateSession(project, activeSession, buttonsContainer, historyContainerLeft, true);

    renderReviewPlan(project, historyContainerLeft);
    renderProgressionGraph(project, historyContainerLeft);
    renderHistorySession(project, historyContainerLeft);

    return container;
}


function renderReviewPlan(project, container) {

    if (project.reviewChapterTitles.length == 0)
        return;

    const rowContainer = document.createElement('div');
    rowContainer.id = 'summary-container';
    rowContainer.style.display = 'flex';
    rowContainer.style.paddingTop = '10px';
    rowContainer.style.flexDirection = 'row';
    rowContainer.addEventListener('click', (e) => {

        if (rowContainer.disabled)
            return;

        rowContainer.disabled = true;
        showExamEnded(project);
    });
    container.appendChild(rowContainer);

    const summaryDiv = document.createElement('div');
    rowContainer.appendChild(summaryDiv);

    addHeader(summaryDiv, translationel['recommendedReading'][lang],
        translationel['hintRecommendedReading'][lang], 'subitem-header');

    const row = document.createElement('div');
    row.classList.add('review-summary-button');
    row.style.width = '243px';
    summaryDiv.appendChild(row);

    const img = document.createElement('img');
    img.src = '../images/icons8/id-18879-size-24-color-000000-6bc3f262.png';
    row.appendChild(img);

    const list = document.createElement('div');
    row.appendChild(list);

    var line = document.createElement('div');
    line.classList.add('line');
    line.innerText = project.reviewChapterTitles[0];
    list.appendChild(line);

    if (project.reviewChapterTitles.length > 1) {

        line = document.createElement('div');
        line.classList.add('line');
        line.innerText = project.reviewChapterTitles[1];
        list.appendChild(line);
    }
}


// ------------------------------------------------------
// Draw an XY-axis graph on a canvas. The graph represents
// the user's learning progression.
// ------------------------------------------------------
function renderProgressionGraph(project, container) {

    const rowContainer = document.createElement('div');
    rowContainer.id = 'graph-container';
    rowContainer.style.display = 'flex';
    rowContainer.style.paddingTop = '10px';
    rowContainer.style.flexDirection = 'row';
    container.appendChild(rowContainer);


    // *** Performance graph
    const perfDiv = document.createElement('div');
    rowContainer.appendChild(perfDiv);

    addHeader(perfDiv, translationel['performanceOvertTime'][lang],
        translationel['hintPerformance'][lang], 'subitem-header');

    const canvasPerfDiv = document.createElement('div');
    canvasPerfDiv.style.borderRadius = '5px';
    canvasPerfDiv.style.border = '1px solid #bbb';
    canvasPerfDiv.style.backgroundColor = 'white';
    canvasPerfDiv.style.alignItems = 'center';
    canvasPerfDiv.style.display = 'flex';
    canvasPerfDiv.style.flexDirection = 'column';
    canvasPerfDiv.style.width = '170px';
    perfDiv.appendChild(canvasPerfDiv);

    const perfCanvas = document.createElement('canvas');
    perfCanvas.width = '180';
    perfCanvas.height = '60';
    perfCanvas.style.position = 'relative';
    perfCanvas.style.top = 0;
    perfCanvas.style.left = 0;
    perfCanvas.style.paddingTop = '5px';
    canvasPerfDiv.appendChild(perfCanvas);

    const data = project.sessions
        .filter(session => session.isActive === false)
        .map(session => session.successRate);

    drawLineGraph(data, perfCanvas);


    // *** Rate stats
    const rateDiv = document.createElement('div');
    rateDiv.style.marginLeft = '5px';
    rowContainer.appendChild(rateDiv);

    let successRate = project.successRate;

    addHeader(rateDiv, translationel['successRate'][lang],
        translationel['hintRate'][lang], 'subitem-header');

    const canvasRateDiv = document.createElement('div');
    canvasRateDiv.style.borderRadius = '5px';
    canvasRateDiv.style.border = '1px solid #bbb';
    canvasRateDiv.style.backgroundColor = 'white';
    canvasRateDiv.style.width = '65px';
    canvasRateDiv.style.height = '65px';
    rateDiv.appendChild(canvasRateDiv);

    const rateCanvasParent = document.createElement('div');
    rateCanvasParent.style.marginBottom = '5px';
    rateCanvasParent.style.marginTop = '5px';
    rateCanvasParent.style.height = '55px';
    rateCanvasParent.style.display = 'flex';
    rateCanvasParent.style.flexDirection = 'column';
    rateCanvasParent.style.justifyContent = 'flex-end';  // Align content to the bottom
    rateCanvasParent.style.position = 'relative';
    rateCanvasParent.style.alignItems = 'center';
    canvasRateDiv.append(rateCanvasParent);

    const rateCanvas = document.createElement('div');
    rateCanvas.style.width = '45px';
    rateCanvas.style.height = `${successRate}%`;
    rateCanvas.style.alignItems = 'center';
    rateCanvas.style.fontSize = '18px';
    rateCanvas.style.fontWeight = 'bold';
    rateCanvas.style.borderRadius = '4px';
    rateCanvas.style.backgroundColor = getStrokeColor(successRate);
    rateCanvas.style.textAlign = 'center';
    rateCanvasParent.appendChild(rateCanvas);

    const rateText = document.createElement('div');
    rateText.style.fontSize = '14px';
    rateText.style.fontWeight = 'bold';
    rateText.style.color = getFillColor(successRate);
    rateText.innerText = `${successRate}%`;
    rateText.style.position = 'absolute';
    rateText.style.bottom = '5px';
    rateText.style.left = '50%';
    rateText.style.transform = 'translateX(-50%)';
    rateCanvasParent.appendChild(rateText);
}


// ------------------------------------------------------
// Add button to create or continue a session
// ------------------------------------------------------
function renderActiveOrCreateSession(project, activeSession, buttonContainer, historyContainer, hideMenu) {

    if (activeSession != null) {

        const button = renderGoSessionButton(activeSession, project, hideMenu);
        buttonContainer.appendChild(button);

    } else {
        const button = renderTerminateButton(project, buttonContainer, historyContainer, hideMenu);
        buttonContainer.appendChild(button);
    }
}


// ------------------------------------------------------
// Render the go-session button for the project's active session.
// ------------------------------------------------------
function renderGoSessionButton(activeSession, project, hideMenu) {

    const sessionContainer = document.createElement('div');
    sessionContainer.setAttribute('data-project-id', project.id);
    sessionContainer.setAttribute('data-session-id', activeSession.id);
    sessionContainer.style.marginTop = '15px';
    sessionContainer.style.borderRadius = '10px';
    sessionContainer.style.marginBottom = '2px';
    sessionContainer.style.color = 'black';
    sessionContainer.style.backgroundColor = 'transparent';

    let startedDate = getDayAndMonth(activeSession.startedDate);

    const textDiv = document.createElement('div');
    textDiv.style.fontSize = '12px';
    textDiv.style.color = 'navy';
    textDiv.style.fontWeight = 'bold';
    textDiv.innerText = translationel['sessionBegun'][lang]
        .replace('{date}', startedDate);
    sessionContainer.appendChild(textDiv);


    const goContainer = document.createElement('div');
    goContainer.classList.add('go-session-container');
    goContainer.style.cursor = 'pointer';
    goContainer.addEventListener('click', async (e) => {

        e.stopPropagation();

        if (goContainer.disabled)
            return;

        goContainer.disabled = true;

        if (hideMenu == true)
            document.getElementById("left-main-menu").click();

        await playSession(project);
    });

    const goButton1 = document.createElement('img');
    goButton1.src = '../images/icons8/id-ro6d8kA3GXyL-size-24-color-000000-f4156a67.png';
    goButton1.style.margin = '2px';
    goButton1.style.marginRight = '10px';
    goContainer.appendChild(goButton1);

    const goLabel = document.createElement('div');
    goLabel.innerText = translationel['backToSession'][lang];
    goLabel.style.fontWeight = 'bold';
    goContainer.appendChild(goLabel);

    const goButton2 = document.createElement('img');
    goButton2.src = '../images/icons8/id-60523-size-24-color-000000-d4acbfaf.png';
    goButton2.style.margin = '2px';
    goButton2.style.marginLeft = '10px';
    goContainer.appendChild(goButton2);

    sessionContainer.appendChild(goContainer);

    return sessionContainer;
}


// ------------------------------------------------------
// Render the terminate-and-start-new-session button from 
// the report at the end of the active session.
// ------------------------------------------------------
function renderStartNewSessionFromReport(project, buttonContainer) {

    const createSession = document.createElement('div');
    createSession.classList.add('create-session-container');
    createSession.style.cursor = 'pointer';
    createSession.style.alignItems = 'center';
    createSession.setAttribute('data-project-id', project.id);
    createSession.addEventListener('click', async (e) => {

        e.stopPropagation();

        await createProjectSession(project.id);

        // Refresh the project object updated after the API call
        var _project = projects.items.find(item => item.id === project.id);
        await playSession(_project);
    });

    buttonContainer.appendChild(createSession);

    const goButton1 = document.createElement('img');
    goButton1.src = '../images/icons8/id-6895-size-24-color-000000-df0d3296.png';
    goButton1.style.margin = '2px';
    createSession.appendChild(goButton1);

    const createLabel = document.createElement('div');
    createLabel.innerText = translationel['beginSession'][lang];
    createLabel.style.fontWeight = 'bold';
    createLabel.style.marginLeft = '5px';
    createSession.appendChild(createLabel);
}


// ------------------------------------------------------
// Render the terminate-session button for the project.
// ------------------------------------------------------
function renderTerminateButton(project, buttonContainer, historyContainer, hideMenu) {

    const createSession = document.createElement('div');
    createSession.classList.add('create-session-container');
    createSession.style.cursor = 'pointer';
    createSession.style.alignItems = 'center';
    createSession.setAttribute('data-project-id', project.id);
    createSession.addEventListener('click', async (e) => {

        e.stopPropagation();

        if (createSession.disabled)
            return;

        createSession.disabled = true;

        await createProjectSession(project.id);

        // Replace the begin-session with active-session options
        createSession.remove();

        var session = project.sessions[project.sessions.length - 1];

        if (historyContainer) {
            renderActiveOrCreateSession(project, session, buttonContainer, historyContainer, hideMenu);
            renderTerminateSession(project, session, buttonContainer, historyContainer, hideMenu);
        }

        if (hideMenu == true)
            document.getElementById("left-main-menu").click();

        await playSession(project);

    });

    const goButton1 = document.createElement('img');
    goButton1.src = '../images/icons8/id-6895-size-24-color-000000-df0d3296.png';
    goButton1.style.margin = '2px';
    createSession.appendChild(goButton1);

    const createLabel = document.createElement('div');
    createLabel.innerText = translationel['beginSession'][lang];
    createLabel.style.fontWeight = 'bold';
    createLabel.style.marginLeft = '5px';
    createSession.appendChild(createLabel);

    return createSession;
}


// ------------------------------------------------------
// Add a button to close a session
// ------------------------------------------------------
function renderTerminateSession(project, activeSession, buttonContainer, historyContainer, hideMenu) {

    const sessionContainer = document.createElement('div');
    sessionContainer.setAttribute('data-project-id', project.id);
    sessionContainer.setAttribute('data-session-id', activeSession.id);
    sessionContainer.style.borderRadius = '10px';
    sessionContainer.style.marginBottom = '2px';
    sessionContainer.style.color = 'black';
    sessionContainer.style.backgroundColor = 'transparent';

    const terminatedButton = document.createElement('div');
    terminatedButton.classList.add('go-session-container');
    terminatedButton.classList.add('delete-button');
    terminatedButton.style.cursor = 'pointer';
    terminatedButton.addEventListener('click', async (e) => {

        e.stopPropagation();

        if (terminatedButton.disabled)
            return;

        terminatedButton.disabled = true;

        await terminatedRevisionSession(project.id, activeSession.id);

        buttonContainer.innerHTML = '';
        renderActiveOrCreateSession(project, null, buttonContainer, historyContainer, hideMenu);

        historyContainer.innerHTML = '';
        renderReviewPlan(project, historyContainer);
        renderProgressionGraph(project, historyContainer);
        renderHistorySession(project, historyContainer);

        document.getElementById('presenter-container').style.display = 'none';
        document.getElementById('presenter-welcome').style.display = 'grid';
    });

    const goButton1 = document.createElement('img');
    goButton1.src = '../images/icons8/id-42768-size-24-color-000000-5f364274.png';
    goButton1.style.margin = '2px';
    goButton1.style.marginRight = '10px';
    terminatedButton.appendChild(goButton1);

    const goLabel = document.createElement('div');
    goLabel.innerText = translationel['endSession'][lang];
    goLabel.style.fontWeight = 'bold';
    terminatedButton.appendChild(goLabel);

    const goButton2 = document.createElement('img');
    goButton2.src = '../images/icons8/id-AqDEb8mCIrk9-size-24-color-000000-cc4a3708.png';
    goButton2.style.margin = '2px';
    goButton2.style.marginLeft = '10px';
    terminatedButton.appendChild(goButton2);

    sessionContainer.appendChild(terminatedButton);

    buttonContainer.appendChild(sessionContainer);
}


// ------------------------------------------------------
// Append session history list for a project.
// ------------------------------------------------------
function renderHistorySession(project, container) {

    let historySession = project.sessions.find(session => session.isActive === false);
    if (historySession) {

        // History header
        const sessionHeader = document.createElement('div');
        sessionHeader.innerText = translationel['sessionResults'][lang]
            + (project.sessions.length > 1 ? 's' : '');

        sessionHeader.style.fontWeight = 'bold';
        sessionHeader.style.marginTop = '15px';
        sessionHeader.style.marginBottom = '5px';
        sessionHeader.style.fontSize = '12px';
        container.appendChild(sessionHeader);


        // Prepare the collapsed div to display more than [n] session items.
        // The user can click on "more" to display the entire list.
        const containerMore = document.createElement('div');
        containerMore.style.width = '100%';
        containerMore.style.display = 'flex';
        containerMore.style.justifyContent = 'center';

        // > session items
        const moreContent = document.createElement('div');
        moreContent.style.display = 'none';
        moreContent.style.width = '100%';
        moreContent.id = 'more-content';

        // > link to display all items
        const moreIcon = document.createElement('img');
        moreIcon.id = 'show-more';
        moreIcon.style.padding = '5px';
        moreIcon.src = '../images/icons8/id-87939-size-20-color-777777-98a33558.png';
        moreIcon.addEventListener('click', (e) => {
            e.stopPropagation();
            moreIcon.remove();
            moreContent.style.display = 'block';
        });
        containerMore.appendChild(moreIcon);
        containerMore.appendChild(moreContent)


        let moreThreshold = project.sessions.length <= 4 ? 4 : 3;


        // Render the list of sessions for the user
        project.sessions.filter(s => s.isActive == false).reverse().forEach((session, index) => {

            if (index < moreThreshold) {

                const sessionItem = renderHistorySessionItem(project, session);
                container.appendChild(sessionItem);

            } else if (index == moreThreshold) {

                container.appendChild(containerMore);
            }

            if (index >= moreThreshold) {

                const sessionItem = renderHistorySessionItem(project, session);
                moreContent.appendChild(sessionItem);
            }
        });
    }
}


// ------------------------------------------------------
// Append session history item for a project.
// ------------------------------------------------------
function renderHistorySessionItem(project, session) {

    const sessionContainer = document.createElement('div');
    sessionContainer.setAttribute('data-project-id', project.id);
    sessionContainer.setAttribute('data-session-id', session.id);
    sessionContainer.style.borderRadius = '5px';
    sessionContainer.style.marginBottom = '2px';
    sessionContainer.style.padding = '2px';
    sessionContainer.style.color = 'black';


    let endedDate = session.endedDate != null
        ? getDayAndMonth(session.endedDate) : null;

    const span1 = document.createElement('span');
    span1.innerText = translationel['sessionEnded1_2'][lang].replace('{date}', endedDate) + ' ';

    const textDiv = document.createElement('div');
    textDiv.style.fontSize = '12px';
    textDiv.appendChild(span1);

    const percentValue = document.createElement('span');
    percentValue.innerText = `${session.successRate}%`;
    percentValue.style.fontWeight = 'bold';
    percentValue.style.borderRadius = '6px';
    percentValue.style.color = 'white';
    percentValue.style.paddingLeft = '3px';
    percentValue.style.paddingRight = '3px';
    textDiv.appendChild(percentValue);

    const span3 = document.createElement('span');
    span3.innerText = ' ' + translationel['sessionEnded2_2'][lang];
    textDiv.appendChild(span3);

    if (session.successRate < 60) {
        // Dark and soft red
        sessionContainer.style.border = '2px solid #7A0000';
        sessionContainer.style.backgroundColor = '#FFB4B4';
        percentValue.style.backgroundColor = '#7A0000';
    } else if (session.successRate < 80) {
        // Dark and soft orange
        sessionContainer.style.border = '2px solid #A65317';
        sessionContainer.style.backgroundColor = '#FFC8AA';
        percentValue.style.backgroundColor = '#A65317';
    } else if (session.successRate < 95) {
        // Dark and soft green
        sessionContainer.style.border = '2px solid #003D00';
        sessionContainer.style.backgroundColor = '#B4E6B4';
        percentValue.style.backgroundColor = '#003D00';
    } else {
        // Dark and soft gold
        sessionContainer.style.border = '2px solid #7A6600';
        sessionContainer.style.backgroundColor = '#F0DC82';
        percentValue.style.backgroundColor = '#7A6600';
    }

    sessionContainer.style.opacity = '0.85';
    sessionContainer.appendChild(textDiv);

    return sessionContainer;
}


// ------------------------------------------------------
// Append session history item for a project.
// ------------------------------------------------------
function appendExamsToCollection(collectionItem) {

    collection.items.forEach(item => {

        const rowContainer = document.createElement('div');
        rowContainer.classList.add('no-select');
        rowContainer.classList.add('collection-item-holder');
        rowContainer.style.backgroundColor = 'rgb(0 64 133 / 6%)';
        rowContainer.style.padding = '5px';
        rowContainer.style.marginRight = '2px';
        rowContainer.style.marginBottom = '5px';
        rowContainer.style.borderRadius = '5px';
        rowContainer.style.border = '1px dotted #666';
        rowContainer.style.display = 'flex';

        const checkbox = document.createElement('input');
        checkbox.classList.add('exam-checkbox');
        checkbox.type = 'checkbox';
        checkbox.addEventListener('click', (e) => {

            // Calculate the number of selected checkboxes.
            const checkboxes = document.querySelectorAll('input.exam-checkbox[type="checkbox"]');
            const checkedCount = [...checkboxes].reduce((count, checkbox) => count + (checkbox.checked ? 1 : 0), 0);

            // Validates > 3 because when this event is fired, the current checkbox is now checked.
            if (checkedCount > 3) {
                checkbox.checked = false;
                showExamMenuMessage(
                    translationel['projectExamCountViolation'][lang]
                        .replace('{max}', projects.maxExamsCountPolicy));
            }

            e.stopPropagation();
        });

        checkbox.style.marginRight = '10px';
        checkbox.setAttribute('data-eid', item.bid);
        rowContainer.appendChild(checkbox);

        rowContainer.addEventListener('click', (e) => {

            e.stopPropagation();
            checkbox.click();
        });

        const parentRow = document.createElement('div');
        rowContainer.appendChild(parentRow);

        const row = document.createElement('div');
        row.classList.add('collection-item-value')
        row.innerText = item.title;
        row.style.fontWeight = 'bold';
        row.classList.add('text');
        parentRow.appendChild(row);

        const description = document.createElement('div');

        // Format date time
        const created = new Date(item.created);
        const formattedDate = lang == 'fr'
            ? created.toLocaleDateString('fr-CA', { month: 'long', year: 'numeric' })
            : created.toLocaleDateString('en-CA', { month: 'long', year: 'numeric' })

        description.innerText = formattedDate
        description.style.fontSize = '14px';
        description.classList.add('text');
        parentRow.appendChild(description);

        collectionItem.appendChild(rowContainer);
    });
}


// ------------------------------------------------------
// Append the "Create Project" option at the bottom of the menu.
// ------------------------------------------------------
async function appendCreateProject(collectionContainer, itemsElements) {

    const createLearning = document.createElement('button');
    createLearning.style.paddingTop = '20px';
    createLearning.style.paddingBottom = '20px';
    createLearning.style.display = 'flex';
    createLearning.style.alignItems = 'center';
    createLearning.style.justifyContent = 'center';

    // Project name
    addHeader(collectionContainer, translationel['projectName'][lang],
        translationel['hintProjectName'][lang], 'collection-input-label');


    const projectName = document.createElement('input');
    projectName.id = 'collection-project-name';
    projectName.classList.add('collection-input-text');
    projectName.type = 'text';
    projectName.maxLength = 50;
    projectName.minLength = 5;
    projectName.style.marginBottom = '5px';
    projectName.autocomplete = 'off'
    projectName.addEventListener('click', (e) => e.stopPropagation());
    projectName.addEventListener('keydown', (e) => {
        e.stopPropagation();

        if (e.key === "Enter")
            createLearning.click();
    });
    collectionContainer.appendChild(projectName);


    // Effort
    addHeader(collectionContainer, translationel['effortName'][lang],
        translationel['hintEffort'][lang], 'collection-input-label');

    const effortLevel = document.createElement('select')
    effortLevel.id = 'selEffortLevel';
    effortLevel.addEventListener('click', (e) => {
        e.stopPropagation();
    });
    collectionContainer.appendChild(effortLevel);

    const option1 = document.createElement('option');
    option1.value = '1';
    option1.text = translationel['effortLevel1'][lang];
    effortLevel.appendChild(option1);
    const option2 = document.createElement('option');
    option2.value = '2';
    option2.selected = true;
    option2.text = translationel['effortLevel2'][lang];
    effortLevel.appendChild(option2);
    const option3 = document.createElement('option');
    option3.value = '3';
    option3.text = translationel['effortLevel3'][lang];
    effortLevel.appendChild(option3);


    // Add status bar
    const statusbarDiv = document.createElement('div');
    statusbarDiv.id = 'exam-menu-statusbar';
    statusbarDiv.style.height = '24px';
    statusbarDiv.style.borderRadius = '5px';
    statusbarDiv.style.backgroundColor = 'transparent';
    statusbarDiv.style.marginTop = '5px';
    statusbarDiv.style.marginBottom = '5px';
    statusbarDiv.style.paddingLeft = '5px';
    statusbarDiv.style.paddingRight = '5px';
    collectionContainer.appendChild(statusbarDiv);


    // Button
    createLearning.innerText = translationel['createLearning'][lang];
    createLearning.addEventListener('click', async (event) => {

        event.stopPropagation();

        const min = 5;
        const max = 50;

        if (projectName.value.length < min) {
            showExamMenuMessage(translationel['projetNameMinLenViolation'][lang].replace('{min}', min))
            return;
        }

        if (projectName.value.length > max) {
            showExamMenuMessage(translationel['projetNameMaxLenViolation'][lang].replace('{max}', max))
            return;
        }

        // Get checked exams
        const elements = itemsElements.querySelectorAll('.exam-checkbox');
        const eids = Array.from(elements)
            .filter(element => element.checked)
            .map(element => element.getAttribute('data-eid'));

        if (eids.length == 0) {
            showExamMenuMessage(translationel['projetNameExamsCountPolicy'][lang])
            return;
        }

        createLearning.style.backgroundColor = 'gray';
        await createProject(projectName.value, selEffortLevel.value, eids);

        await renderProjectsCollection();

        toggleRightMainMenu(event);
        toggleLeftMainMenu(event);

        createLearning.style.backgroundColor = '';
    });

    collectionContainer.appendChild(createLearning);
}

function clearCollectionUserInputs(mainMenu) {

    mainMenu.querySelectorAll('input[type="checkbox"]')
        .forEach(input => input.checked = false);

    mainMenu.querySelectorAll('input[type="text"]')
        .forEach(input => input.value = '');

    document.getElementById('presenter-container').style.display = 'none';
    document.getElementById('presenter-welcome').style.display = 'grid';
}
