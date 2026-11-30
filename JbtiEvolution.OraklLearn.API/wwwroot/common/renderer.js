// ---------------------------------------------------------
// Updates the progress bar to reflect the current exam progress.
// ---------------------------------------------------------
function startProgress(progress) {
    const progressBar = document.getElementById("progress-bar");

    if (progressBar) // Check because the exam editor does not have a progress bar
        progressBar.style.width = progress + "%"; // Update bar width
}


// ---------------------------------------------------------
// Function to update the banner
// ---------------------------------------------------------
function updateBanner() {

    const progress = Math.floor(answeredIds.length / totalQuestions * 100);
    startProgress(progress);
}


// ----------------------------------------------------------
// Create the exam user-view for each questions
// ----------------------------------------------------------
function renderQuestionsExam() {

    const form = document.getElementById('examFormQuestions');
    data.questions.forEach((q, index) => renderQuestionExamItem(q, index, form));

    // Panel displayed when no question is shown after applying a filter
    form.appendChild(createExamNoQuestionDiv());

    initializeLineLink();
    initializeFlow();
}


// ----------------------------------------------------------
// Create the exam user-view for a question
// ----------------------------------------------------------
function renderQuestionExamItem(question, index, form) {

    const qWrapper = document.createElement('div');
    qWrapper.classList.add('questionWrapper', 'text');
    qWrapper.id = `question-${index}`;
    qWrapper.setAttribute('data-question-index', index);
    question.questionWrapper = qWrapper;

    // Affichage du texte de la question
    const questionDiv = document.createElement('div');
    questionDiv.classList.add('question', 'text');
    questionDiv.style.alignItems = 'flex-start';
    questionDiv.style.display = 'flex';

    const questionNumDiv = document.createElement('div');
    questionNumDiv.textContent = `${question.index}. `;
    questionNumDiv.classList.add('question-number');
    questionDiv.appendChild(questionNumDiv);

    const qTextSpan = document.createElement('span');
    qTextSpan.style.paddingBottom = '3px';
    setSanitizedHtml(qTextSpan, question.questionText);
    questionDiv.appendChild(qTextSpan);

    // Creation of the options menu for the question
    optionsContainer = createExamMenuQuestions(qWrapper, index);
    questionDiv.appendChild(optionsContainer);

    // Final addition to qWrapper and the form
    qWrapper.appendChild(questionDiv);
    form.appendChild(qWrapper);

    // Create the options based on the question type with input type inversion
    if (question.questionKind === 'choices')
        createQuestionChoicesExam(question, qTextSpan, qWrapper, index);
    else if (question.questionKind === 'yesno' || question.questionKind === 'select')
        createQuestionSelectExam(question, qTextSpan, qWrapper, index);
    else if (question.questionKind === 'text')
        createQuestionTextboxExam(question, qTextSpan, qWrapper, index);
    else if (question.questionKind === 'wordbox')
        createQuestionWordboxExam(question, qTextSpan, qWrapper, index);
    else if (question.questionKind === 'finderror')
        createQuestionFindErrorExam(question, qTextSpan, qWrapper, index);
    else if (question.questionKind === 'linelink')
        createQuestionLineLinkExam(question, qTextSpan, qWrapper, index);
    else if (question.questionKind === 'matrixcategory')
        createQuestionMatrixCategoryExam(question, qTextSpan, qWrapper, index);
    else if (question.questionKind === 'flow')
        createQuestionFlowExam(question, qTextSpan, qWrapper, index);
    else if (question.questionKind === 'scrambled')
        createQuestionScrambledExam(question, qTextSpan, qWrapper, index);
    else if (question.questionKind === 'intruder')
        createQuestionIntruderExam(question, qTextSpan, qWrapper, index);
    else {
        const unknownDiv = document.createElement('div');
        unknownDiv.id = `question-q${index}-unknown`;
        unknownDiv.style.fontSize = '22px';
        unknownDiv.style.fontWeight = 'bold';
        unknownDiv.style.color = 'red'
        unknownDiv.innerText = translations['unkownQuestionType'][lang];
        qWrapper.appendChild(unknownDiv);
    }
}


// ----------------------------------------------------------
// Creates and returns a 'no question' panel with a message
// and a button to reset filters.
// ----------------------------------------------------------
function createExamNoQuestionDiv() {

    // Panel displayed when no question is displayed
    const noQuestion = document.createElement('div');
    noQuestion.classList.add('noQuestion', 'text');
    noQuestion.id = 'noQuestion';
    noQuestion.addEventListener('click', () => hideMenusExam());

    const noQuestionText = document.createElement('span');
    noQuestionText.classList.add('noQuestionText');
    noQuestionText.id = 'noQuestionText';
    noQuestion.appendChild(noQuestionText);

    const br1 = document.createElement('br');
    noQuestion.appendChild(br1);
    const br2 = document.createElement('br');
    noQuestion.appendChild(br2);

    const resetFilter = document.createElement('button');
    resetFilter.id = 'noQuestionButton';
    resetFilter.innerText = translations['releaseFilter'][lang];
    resetFilter.addEventListener('click', () => menuReleaseFilter());
    noQuestion.appendChild(resetFilter);

    return noQuestion;
}


// ----------------------------------------------------------
// Handles the correction process for the exam, evaluating 
// all questions, updating the UI, calculating the score, 
// and generating a report.
// ----------------------------------------------------------
function correctAnswers(e) {

    e.stopPropagation();

    done = true;
    hideMenusExam();
    resetReportAdvisor();

    sleep(400).then(() => {
        console.log("wait to remove the exam states");
    });


    document.getElementById('user-progress').style.display = 'none';

    let score = 0;
    let maxScore = 0;

    data.questions.forEach((q, index) => correctAnswerItem(q, index));

    document.querySelectorAll('.user-input').forEach(input => {
        input.disabled = true;
        input.classList.add('input-text-disabled');
    });

    // Score calculation
    const finalScore = ((score / maxScore) * 100).toFixed(0); // Adapt based on the total points
    document.getElementById('scoreText').textContent = `${finalScore}%`;
    document.getElementById('score').style.display = 'flex';

    document.getElementById('btnRunning').style.display = 'none';
    document.getElementById('btnReport').style.display = '';
    document.getElementById('menuFilterCorrect').setAttribute('data-disabled', false);
    document.getElementById('menuFilterIncorrect').setAttribute('data-disabled', false);

    reportAdvisor(finalScore, bookUrl);

    window.scrollTo(0, 0);
}


// ----------------------------------------------------------
// Proceed to the answer correction for the question.
// ----------------------------------------------------------
function correctAnswerItem(question, index) {

    const questionWrapper = document.getElementById(`question-${index}`);

    if (questionWrapper.getAttribute('data-corrected') == 'yes')
        return;

    questionWrapper.setAttribute('data-corrected', 'yes');

    if (question.questionKind === 'choices')
        correctQuestionChoices(question, questionWrapper, index);
    else if (question.questionKind === 'yesno' || question.questionKind === 'select')
        correctQuestionSelect(question, questionWrapper, index);
    else if (question.questionKind === 'text')
        correctQuestionText(question, questionWrapper);
    else if (question.questionKind === 'wordbox')
        correctQuestionWordbox(question, questionWrapper, index);
    else if (question.questionKind === 'finderror')
        correctQuestionFindError(question, questionWrapper, index);
    else if (question.questionKind === 'linelink')
        correctQuestionLineLink(question, questionWrapper, index);
    else if (question.questionKind === 'matrixcategory')
        correctQuestionMatrixCategory(question, questionWrapper, index);
    else if (question.questionKind === 'flow')
        correctQuestionFlow(question, questionWrapper, index);
    else if (question.questionKind === 'scrambled')
        correctQuestionScrambled(question, questionWrapper, index);
    else if (question.questionKind === 'intruder')
        correctQuestionIntruder(question, questionWrapper, index);


    // Add the explanation of the correct answer and the link to the source document.
    const docSource = document.createElement('div');
    docSource.classList.add("explanation");
    questionWrapper.appendChild(docSource);

    const docSourceHeader = document.createElement('div');
    docSourceHeader.classList.add('explanationHeader');
    docSourceHeader.classList.add("text");
    docSourceHeader.style.fontSize = questionWrapper.style.fontSize;
    docSourceHeader.innerText = "Explication";
    docSource.appendChild(docSourceHeader);

    const docSourceExplanation = document.createElement('span');
    docSourceExplanation.innerText = removeEndingPeriod(question.explanation) + " (";
    docSourceExplanation.classList.add("text");
    docSourceExplanation.style.fontSize = questionWrapper.style.fontSize;
    docSource.appendChild(docSourceExplanation);

    const link = document.createElement('a');
    link.classList.add("text");
    link.textContent = 'source';
    link.target = '_blank';

    link.href = `/bookreader.html?bid=${question.bid}&chp=${question.chapterIndex}`;
    docSource.appendChild(link);

    const docSourcePoint = document.createElement('span');
    docSourcePoint.classList.add("text");
    docSourcePoint.innerText = ").";

    docSource.appendChild(docSourcePoint);
}
