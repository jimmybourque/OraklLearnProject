let currentQuestionIndex = -1;
let revisionProgressValue = null;
let revisionProgressMax = null;
let gettingNextQuestionBlock = false;
let currentProject = null;

function resetRevisionContextValues() {
    currentQuestionIndex = -1;
    revisionProgressValue = null;
    revisionProgressMax = null;
    gettingNextQuestionBlock = false;
    currentProject = null;
}


// -----------------------------------------------------------------
// -----------------------------------------------------------------
// Begin the practice session by displaying one question at a time.
// -----------------------------------------------------------------
async function playSession(project) {

    resetRevisionContextValues();
    currentProject = project;

    var _ses = project.sessions[project.sessions.length - 1];
    await getQuestionsBlock(project.id, _ses.id);

    document.getElementById('presenter-welcome').style.display = 'none';

    // Refresh the object updated by the API call
    var session = project.sessions[project.sessions.length - 1];

    const canvas = resetPresenterContainer();

    const logo = document.createElement('img');
    logo.style.position = 'absolute';
    logo.style.float = 'left';
    logo.style.zIndex = '10';
    logo.style.bottom = '60px';
    logo.style.opacity = '0.07';
    logo.style.maskImage = 'linear-gradient(to bottom, rgba(0, 0, 0, 0) 0%, rgba(0, 0, 0, 1) 30%, rgba(0, 0, 0, 1) 100%)';
    logo.style.width = '100%';

    logo.src = '/images/front-book-studying.png';
    canvas.appendChild(logo);

    renderTopBanner(canvas, project.name);

    // Container of the question layout
    const questionWrapper = document.createElement('div');
    questionWrapper.classList.add('scroll-vertical');
    questionWrapper.style.flex = '1';
    questionWrapper.style.margin = '10px 5px 10px 5px';
    questionWrapper.style.zIndex = '10000';
    questionWrapper.id = 'question-wrapper';
    canvas.appendChild(questionWrapper);


    // Stop here if the session is finished
    if (project.nextBlock.questionsBlock.progressValue ==
        project.nextBlock.questionsBlock.questionCount) {

        showExamEnded(project);
        return;
    }

    renderNextQuestion(project, session, questionWrapper);
    renderBottomBanner(project, session, canvas, questionWrapper);
}


function resetPresenterContainer() {

    const canvas = document.getElementById('presenter-container');
    canvas.style.height = 'calc(100% - 30px)';
    canvas.style.left = '8px';
    canvas.style.top = '8px';
    canvas.style.width = 'calc(100% - 20px)';
    canvas.style.height = 'calc(100% - 20px)';
    canvas.style.display = 'flex';
    canvas.style.flexDirection = 'column';
    canvas.style.position = 'fixed';
    canvas.style.backgroundColor = '#333';
    canvas.style.borderRadius = '10px';
    canvas.style.border = '2px solid gray';
    canvas.style.overflow = 'hidden';
    canvas.style.padding = '0px';
    canvas.innerHTML = '';

    return canvas;
}


// -----------------------------------------------------------------
// Create the banner at the top of the user view.
// The progression is displayed to the user.
// -----------------------------------------------------------------
function renderTopBanner(canvas, projectName) {

    const banner = document.createElement('div');
    banner.style.height = '38px';
    banner.style.left = '0px';
    banner.style.top = '0px';
    banner.style.right = '0px';
    banner.style.borderRadius = '8px';
    banner.style.backgroundColor = 'white';
    canvas.appendChild(banner);


    // Progression
    const progressBar = document.createElement('div');
    progressBar.style.height = '8px';
    progressBar.style.background = '#eee';
    progressBar.style.overflow = 'hidden';
    progressBar.style.boxSizing = 'border-box';
    banner.appendChild(progressBar);

    const progressValue = document.createElement('div');
    progressValue.id = 'session-progress-value';
    progressValue.style.backgroundColor = '#004085';
    progressValue.style.width = '0%';
    progressValue.style.height = '8px';
    progressValue.style.boxSizing = 'border-box';
    progressBar.appendChild(progressValue);


    // Project name
    const titleDiv = document.createElement('div');
    titleDiv.innerText = projectName;
    titleDiv.style.paddingLeft = '5px';
    titleDiv.style.paddingRight = '5px';
    titleDiv.style.margin = '5px';
    titleDiv.style.fontSize = '16px';
    titleDiv.style.fontWeight = 'bold';
    titleDiv.style.textOverflow = 'ellipsis';
    titleDiv.style.whiteSpace = 'nowrap';
    titleDiv.style.boxSizing = 'border-box';
    titleDiv.style.overflow = 'hidden';
    banner.appendChild(titleDiv);
}


// -----------------------------------------------------------------
// Create the banner at the bottom of the user view.
// The user can correct and display the next question.
// -----------------------------------------------------------------
function renderBottomBanner(project, session, canvas, questionWrapper) {

    const banner = document.createElement('div');
    banner.style.height = '50px';
    banner.style.left = '0px';
    banner.style.display = 'flex';
    banner.style.alignItems = 'center';
    banner.style.justifyContent = 'space-between';
    banner.style.borderRadius = '10px';
    banner.style.backgroundColor = '#ddd';
    canvas.appendChild(banner);


    // Display the corrected question to the user
    const correctBtn = document.createElement('button');
    correctBtn.innerText = translationel['correct'][lang];
    correctBtn.style.marginLeft = '5px';
    correctBtn.style.position = 'relatif';
    correctBtn.style.height = '40px';
    correctBtn.style.width = '100px';
    correctBtn.addEventListener('click', (e) => {

        done = true;
        e.stopPropagation();

        nextBtn.disabled = true;
        renderCorrectedQuestion(session);
        nextBtn.disabled = false;
    })
    banner.appendChild(correctBtn);

    // Question Count
    const countDiv = document.createElement('div');
    countDiv.innerText = translationel['questionCount'][lang]
        .replace('{count}', session.questionsBlock.questionCount);
    banner.appendChild(countDiv);


    // Display the next question
    const nextBtn = document.createElement('button');
    nextBtn.innerText = translationel['next'][lang];
    nextBtn.style.marginRight = '5px';
    nextBtn.style.height = '40px';
    nextBtn.style.width = '100px';
    nextBtn.addEventListener('click', async (e) => {

        done = false; // Used by all question types
        draggingId = null; // Used by line-link type
        draggingLetterId = null; // Used by scrambled type

        e.stopPropagation();

        // Check if the call to API not completed yet! That can occur if the user clicks very quickly 
        // multiple times on the next button.
        if (gettingNextQuestionBlock == true)
            return;


        nextBtn.disabled = true;

        SetRevisionQuestionScore(session, questionWrapper);

        // If the current position is question.count - 1, it's because the displayed question is the
        // last one. When the user clicks on "next", it's time to display the session ended message.
        if (revisionProgressValue === revisionProgressMax - 1) {

            // Show 100% in the progress bar
            currentQuestionIndex++;
            await updateProgress(session);

            await setQuestionsAnswersBlock(project.id, session.id, session.questionsBlock.questions);

            showExamEnded(project);

            correctBtn.remove();
            nextBtn.remove();

            await renderProjectsCollection();

        } else {

            // Display the next question and submit answers if the question block is entirely answered.
            await renderNextQuestion(project, session, questionWrapper);
            updateProgress(session);
        }

        nextBtn.disabled = false;
    })
    banner.appendChild(nextBtn);
}


// -----------------------------------------------------------------
// Displays the chapter the user should review to improve their understanding.
// -----------------------------------------------------------------
function showExamEnded(project) {

    document.getElementById('presenter-welcome').style.display = 'none';

    getReviewPlan(project.id)
        .then(result => {

            const canvas = resetPresenterContainer();
            canvas.style.backgroundColor = 'white';

            const mainContainer = document.createElement('div');
            mainContainer.classList.add('no-select');
            mainContainer.classList.add('left-main-menu-vertical-scroll');
            mainContainer.style.paddingBottom = '35px';
            mainContainer.style.backgroundColor = 'white';
            canvas.appendChild(mainContainer);

            renderReviewChapterList(mainContainer, project);


            // Create or goto the active session
            const btnContainer = document.createElement('div');
            btnContainer.style.marginTop = '15px';
            btnContainer.style.padding = '0px 5px 10px 5px';
            btnContainer.style.borderRadius = '8px';
            btnContainer.style.backgroundColor = '#0040850f';
            btnContainer.style.border = '1px solid #607488';
            mainContainer.appendChild(btnContainer);

            const btnInnerContainer = document.createElement('div');
            btnInnerContainer.style.maxWidth = '260px';
            btnContainer.appendChild(btnInnerContainer);

            renderStartNewSessionFromReport(project, btnInnerContainer);

            startPieChartAnimation();
        });
}


function renderReviewChapterList(mainContainer, project) {

    // ---------------------------------------------------
    // COLUMN LEFT: chapters list
    const captionText = document.createElement('div');
    captionText.classList.add('review-caption');
    captionText.innerText = project.name;
    mainContainer.appendChild(captionText);

    const container = document.createElement('div');
    container.style.marginLeft = '5px';
    container.style.marginRight = '5px';
    mainContainer.appendChild(container);

    const score = document.createElement('div');
    score.innerText = translationel['recommendedRate'][lang].replace('{rate}', project.successRate);
    score.style.textAlign = 'center';
    container.appendChild(score);

    const mentionText = document.createElement('div');
    mentionText.classList.add('review-mention');
    mentionText.innerText = reviewPlan.mention;
    container.appendChild(mentionText);

    reviewPlan.reviewChapters.forEach(bookItem => {

        const bookContainer = document.createElement('div');
        bookContainer.classList.add('review-book-container');
        container.appendChild(bookContainer);

        const bookRow = document.createElement('div');
        bookRow.classList.add('review-book-reference');
        bookContainer.appendChild(bookRow);

        const bookIcon = document.createElement('img');
        bookIcon.src = '../images/icons8/id-37917-size-24-color-000000-a1248726.png';
        bookIcon.style.width = '24px';
        bookIcon.style.height = '24px';
        bookRow.appendChild(bookIcon);

        const bookTitle = document.createElement('div');
        bookTitle.innerText = bookItem.title;
        bookRow.appendChild(bookTitle);

        const splitter = document.createElement('div');
        splitter.classList.add('review-splitter');
        bookContainer.appendChild(splitter);

        const columns = document.createElement('div');
        columns.style.display = 'flex';
        columns.style.maxWidth = '310px';
        columns.style.width = '100%';
        columns.style.boxSizing = 'border-box';
        bookContainer.appendChild(columns);


        // ------------------------------------------------------
        // > left: chapter list

        const columnLeft = document.createElement('div');
        columnLeft.style.boxSizing = 'border-box';
        columnLeft.style.maxWidth = '250px';
        columnLeft.style.flex = '1';
        columns.appendChild(columnLeft);

        if (bookItem.chapters.length > 1)
            addHeader(columnLeft, translationel['recommendedChapters'][lang], translationel['recommendedChaptersHint'][lang], 'subitem-header');
        else
            addHeader(columnLeft, translationel['recommendedChapter'][lang], translationel['recommendedChaptersHint'][lang], 'subitem-header');


        bookItem.chapters.forEach(chapterItem => {

            const chapter = document.createElement('div');
            chapter.classList.add('review-summary-button');
            chapter.classList.add('review-chapter-reference');
            chapter.style.width = 'calc(100% - 12px)';
            chapter.style.maxWidth = '250px';
            chapter.addEventListener('click', () => window.open(`/bookreader.html?bid=${bookItem.bid}&chp=${chapterItem.index}`, '_blank'));
            columnLeft.appendChild(chapter);

            const chapterTitle = document.createElement('span');
            chapterTitle.innerText = chapterItem.title;
            chapter.appendChild(chapterTitle);
        });


        // ------------------------------------------------------
        // > right: graph

        const columnRight = document.createElement('div');
        columnRight.style.marginLeft = '5px';
        columnRight.style.display = 'flex';
        columnRight.style.flexDirection = 'column';
        columnRight.style.boxSizing = 'border-box';
        columnRight.style.width = '60px';
        columns.appendChild(columnRight);

        addHeader(columnRight, translationel['incorrectRate'][lang],
            translationel['incorrectRateHint'][lang], 'subitem-header');

        const piechartContainer = document.createElement('div');
        piechartContainer.classList.add('piechart');
        columnRight.appendChild(piechartContainer);

        const piechart = document.createElement('canvas');
        piechart.classList.add('chart');
        piechart.height = 40;
        piechart.width = 40;
        piechart.style.position = 'relative';
        piechart.style.left = 0;
        piechart.style.top = 0;
        piechart.setAttribute('data-measure1-data', bookItem.incorrectRate);
        piechart.setAttribute('data-measure1-color', '#7a0000');
        piechart.setAttribute('data-measure2-data', 100 - bookItem.incorrectRate);
        piechart.setAttribute('data-measure2-color', '#ddd');
        piechartContainer.appendChild(piechart);

        const chartLabel = document.createElement('div');
        chartLabel.classList.add('label');
        chartLabel.innerText = `${bookItem.incorrectRate}%`;
        piechartContainer.appendChild(chartLabel);
    });
}


// -----------------------------------------------------------------
// Replace the existing question with the new one.
// -----------------------------------------------------------------
async function renderNextQuestion(project, session, questionWrapper) {

    questionWrapper.innerHTML = ''; // Release the current question
    currentQuestionIndex++;

    if (project.sessions[project.sessions.length - 1].questionsBlock == null
        || currentQuestionIndex === session.questionsBlock.questions.length) {

        // If the currentQuestionIndex > 1, it's because the question-block swap follows the answered 
        // previous block. When we swap with the new block, we save the previous one.
        if (currentQuestionIndex > 0) {
            setQuestionsAnswersBlock(project.id, session.id, session.questionsBlock.questions);
        }


        if (project.nextBlock?.sessionId != session.id) {
            console.error('internal error: the next-block session ID does not match the expected value');
            return;
        }

        // We swap the current question with the new block.
        session.questionsBlock = project.nextBlock.questionsBlock;
        project.nextBlock = null;
        currentQuestionIndex = 0;
    }

    if (currentQuestionIndex == session.questionsBlock.questions.length - 1) {
        console.log('getting next question block');

        var noAnsweredQuestions = session.questionsBlock.questions.map(question => question.index);
        getNextBlock(project, session, noAnsweredQuestions);
    }

    renderQuestionExamItem(
        session.questionsBlock.questions[currentQuestionIndex],
        currentQuestionIndex,
        questionWrapper);

    updateProgress(session);

    initializeLineLink();
    initializeFlow();
}


// -----------------------------------------------------------------
// Get (async) the next question block and ensure that the user 
// cannot click the next button if the data has not been received yet.
// -----------------------------------------------------------------
async function getNextBlock(project, session, noAnsweredQuestions) {

    gettingNextQuestionBlock = true;
    await getNextQuestionsAnswersBlock(project.id, session.id, noAnsweredQuestions);
    gettingNextQuestionBlock = false;
}


// -----------------------------------------------------------------
// Calculate the current progression of answered questions by the 
// user in the session.
// -----------------------------------------------------------------
async function updateProgress(session) {

    // Calculate the progression of the revision session
    revisionProgressValue = session.questionsBlock.progressValue + currentQuestionIndex;
    revisionProgressMax = session.questionsBlock.questionCount;

    let ratio = Math.round(revisionProgressValue == 0
        ? 0 : revisionProgressValue * 100 / session.questionsBlock.questionCount);

    const value = document.getElementById('session-progress-value');
    value.style.width = `${ratio}%`;
}


// -----------------------------------------------------------------
// Display the corrected question to the user
// -----------------------------------------------------------------
function renderCorrectedQuestion(session) {

    correctAnswerItem(session.questionsBlock.questions[currentQuestionIndex], currentQuestionIndex);
}


// -----------------------------------------------------------------
// Get the correction score for the question.
// 2 = correct, 1 = partially correct, 0 = failed
// -----------------------------------------------------------------
function SetRevisionQuestionScore(session, questionWrapper) {

    var questionData = session.questionsBlock.questions[currentQuestionIndex];
    var questionIndex = currentQuestionIndex;

    let score = 0;

    if (questionData.questionKind === 'choices')
        score = getChoicesCorrectionLevel(questionData, questionIndex);
    else if (questionData.questionKind === 'finderror')
        score = getFindErrorCorrectionLevel(questionData, questionIndex);
    else if (questionData.questionKind === 'flow')
        score = getFlowCorrectionLevel(questionData, questionIndex);
    else if (questionData.questionKind === 'intruder')
        score = getIntruderCorrectionLevel(questionData, questionIndex);
    else if (questionData.questionKind === 'linelink')
        score = getLineLinkCorrectionLevel(questionData, questionIndex);
    else if (questionData.questionKind === 'matrixcategory')
        score = getMatrixCategoryCorrectionLevel(questionData, questionIndex);
    else if (questionData.questionKind === 'scrambled')
        score = getScrambledCorrectionLevel(questionData, questionIndex);
    else if (questionData.questionKind === 'yesno' || questionData.questionKind === 'select')
        score = getSelectCorrectionLevel(questionData, questionIndex);
    else if (questionData.questionKind === 'text')
        score = getTextboxCorrectionLevel(questionWrapper, questionData);
    else if (questionData.questionKind === 'wordbox')
        score = getWordboxCorrectionLevel(questionWrapper, questionData);
    else {
        console.error(`Unsupported question type '${questionData.questionKind}'`);
        score = -1;
    }

    console.log('score : ' + score);
    questionData.scoreLevel = score;
}