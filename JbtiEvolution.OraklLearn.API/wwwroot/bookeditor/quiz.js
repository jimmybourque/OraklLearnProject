// ----------------------------------------------------------
// Refresh the Quiz's question view.
// ----------------------------------------------------------
function refreshViewQuiz() {

    const container = document.getElementById('quiz-container');
    container.innerHTML = '';

    addQuizMinimumData();

    const header = document.createElement('div');
    header.classList.add('quiz-header');
    header.innerText = translationsbe['quizQuestionHeader'][lang];
    container.appendChild(header);

    let isQuestionDeletionEnabled = book.sections[currentSectionIndex].quiz.questions.length > profile.modelPolicies.book.quizzes.questionCount.minimum;

    book.sections[currentSectionIndex].quiz.questions.forEach((questionData, questionIndex) => {

        // Column of all part
        const questionVerticalContainer = document.createElement('div');
        questionVerticalContainer.classList.add('quiz-data-column');
        questionVerticalContainer.setAttribute('data-question-index', questionIndex);
        container.appendChild(questionVerticalContainer);

        // Includes the Question-No at left and the Question-Definition at right.
        const questionHorizontalContainer = document.createElement('div');
        questionHorizontalContainer.classList.add('quiz-data-row');
        questionVerticalContainer.appendChild(questionHorizontalContainer);

        const questionNo = document.createElement('div');
        questionNo.classList.add('quiz-number');
        questionNo.innerText = `${questionIndex + 1}.`;
        questionHorizontalContainer.appendChild(questionNo);

        const qContainer = document.createElement('div');
        qContainer.classList.add('quiz-question-container');
        questionHorizontalContainer.appendChild(qContainer);

        const qIndex = questionIndex;
        const opPolicy = () => quizQuestionPolicy(questionVerticalContainer);
        const opDelete = () => {
            book.sections[currentSectionIndex].quiz.questions.splice(qIndex, 1);
            refreshViewQuiz();
            markEditorModified();
        };

        createQuizQuestionMenu(questionIndex, questionHorizontalContainer, opDelete, isQuestionDeletionEnabled);


        // Question
        const questionHeader = document.createElement('div');
        questionHeader.classList.add('quiz-part-header');
        questionHeader.innerText = translationsbe['quizQuestion'][lang];
        qContainer.appendChild(questionHeader);

        const questionRow = document.createElement('div');
        questionRow.classList.add('quiz-question-row');
        qContainer.appendChild(questionRow);

        const questionText = document.createElement('textarea');
        questionText.classList.add('quiz-question');
        questionText.innerText = questionData.text;
        questionText.autocomplete = 'off';
        questionText.id = `quiz-q${questionIndex + 1}-text`;
        questionText.minLength = profile.modelPolicies.book.quizzes.questionLength.minimum;
        questionText.maxLength = profile.modelPolicies.book.quizzes.questionLength.maximum;
        questionText.placeholder = translationsbe['writeQuestionText'][lang];
        questionText.addEventListener('input', () => {

            questionData.text = questionText.value;
            opPolicy();
            markEditorModified();
        });
        questionRow.appendChild(questionText);


        // Answers
        const answerHeader = document.createElement('div');
        answerHeader.classList.add('quiz-part-header');
        answerHeader.innerText = translationsbe['quizAnswers'][lang];
        qContainer.appendChild(answerHeader);

        let disabledDeletion = questionData.answers.length <= profile.modelPolicies.book.quizzes.answerCount.minimum;

        questionData.answers.forEach((answerData, answerIndex) =>
            addQuizQuestionAnswer(qContainer, questionData, questionIndex, answerData, answerIndex, opPolicy, disabledDeletion));


        // Display the "Add Answer" button unless the maximum limit has been reached.
        if (questionData.answers.length < profile.modelPolicies.book.quizzes.answerCount.maximum) {

            const addAnswer = addQuizButton(qContainer, translationsbe['addQuizAnswer'][lang]);
            addAnswer.style.marginLeft = '-4px';

            addAnswer.addEventListener('click', () => {
                questionData.answers.push({ text: '', isRight: false });
                refreshViewQuiz();
            });
        }


        // Status bar
        const statusbar = document.createElement('div');
        statusbar.classList.add('quiz-question-statusbar');
        questionVerticalContainer.appendChild(statusbar);
        opPolicy(); // Performs immediate policy validation
    });


    // Display the "Add Question" button unless the maximum limit has been reached.
    if (book.sections[currentSectionIndex].quiz.questions.length < profile.modelPolicies.book.quizzes.questionCount.maximum) {

        const addQuestion = addQuizButton(container, translationsbe['addQuizQuestion'][lang])
        addQuestion.style.marginTop = '20px';
        addQuestion.style.marginBottom = '40px';
        addQuestion.addEventListener('click', () => {

            var answers = [];

            for (i = 0; i < profile.modelPolicies.book.quizzes.answerCount.minimum; i++)
                answers.push({ text: '', isRight: i == 0 /* By default, the first answer is assumed to be correct */ });

            book.sections[currentSectionIndex].quiz.questions.push({ text: '', answers: answers });

            refreshViewQuiz();
            container.scrollTo({ top: container.scrollHeight, behavior: 'auto' });
            markEditorModified();
        });
    }
}


// ----------------------------------------------------------
// Render the answers corresponding to the provided question.
// ----------------------------------------------------------
function addQuizQuestionAnswer(container, questionData, questionIndex, answer, answerIndex, opPolicy, disabledDeletion) {

    const answerRow = document.createElement('div');
    answerRow.classList.add('quiz-answer-row');
    container.appendChild(answerRow);

    const answerChoice = document.createElement('input')
    answerChoice.classList.add('quiz-input-radio');
    answerChoice.type = 'radio';
    answerChoice.name = `quiz-q${questionIndex + 1}-answer`;
    answerChoice.checked = answer.isRight == true;
    answerChoice.addEventListener('change', () => {
        answer.isRight = answerChoice.checked;

        questionData.answers.forEach(ans => {
            if (ans != answer) ans.isRight = false;
        });

        opPolicy();
        markEditorModified();
    });
    answerRow.appendChild(answerChoice);

    const answerText = document.createElement('input');
    answerText.classList.add('quiz-answer-text');
    answerText.autocomplete = 'off';
    answerText.minLength = profile.modelPolicies.book.quizzes.answerLength.minimum;
    answerText.maxLength = profile.modelPolicies.book.quizzes.answerLength.maximum;
    answerText.value = answer.text;
    answerText.id = `quiz-q${questionIndex + 1}-a${answerIndex + 1}-text`;
    answerText.placeholder = translationsbe['writeAnswerChoice'][lang];
    answerText.addEventListener('input', () => {
        answer.text = answerText.value;
        opPolicy();
        markEditorModified();
    });
    answerRow.appendChild(answerText);

    const deleteAnswer = document.createElement('img');
    deleteAnswer.src = '../images/icons8/id-4887-size-18-color-000000-bb9a3e90.png';
    deleteAnswer.width = '18';
    deleteAnswer.height = '18'
    deleteAnswer.style.margin = '7px';
    deleteAnswer.style.cursor = disabledDeletion ? null : 'pointer';
    deleteAnswer.style.opacity = disabledDeletion ? '0.3' : null;
    answerRow.appendChild(deleteAnswer);

    if (!disabledDeletion) {

        const ansIndex = answerIndex;

        deleteAnswer.addEventListener('click', () => {
            questionData.answers.splice(ansIndex, 1);
            refreshViewQuiz();
            markEditorModified();
        })
    }
}


// ----------------------------------------------------------
// Validate all data policies for the given question.
// ----------------------------------------------------------
function quizQuestionPolicy(questionContainer) {

    const questionIndex = questionContainer.getAttribute('data-question-index');
    const statusbar = questionContainer.querySelector('div.quiz-question-statusbar');

    function setText(text, iserror) {

        statusbar.innerText = text;
        statusbar.style.color = iserror ? '#ffffff' : null;
        statusbar.style.backgroundColor = iserror ? '#935f26' : null;
    }

    validQuizQuestionPolicy(questionIndex, setText);
}


// ----------------------------------------------------------
// Ensure all data policies are validated for the given 
// question and return an error if one exists.
// ----------------------------------------------------------
function validQuizQuestionPolicy(questionIndex, reportAlert) {

    function normalizeString(str) {
        // Remove accents, spaces, and special characters, and lower-case
        return str.normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "") // remove diacritics
            .replace(/[\W_]+/g, "") // remove non-word chars and underscores
            .toLowerCase();
    }

    let qMin = profile.modelPolicies.book.quizzes.questionLength.minimum;
    let qMax = profile.modelPolicies.book.quizzes.questionLength.maximum;
    let aMin = profile.modelPolicies.book.quizzes.answerLength.minimum;
    let aMax = profile.modelPolicies.book.quizzes.answerLength.maximum;

    questionData = book.sections[currentSectionIndex].quiz.questions[questionIndex];


    // Detect invalid question text length
    if (questionData.text.length < qMin || questionData.text.length > qMax) {

        let error = translationsbe['quizQuestionLengthViolation'][lang]
            .replace('{min}', qMin).replace('{max}', qMax);

        if (reportAlert != null) reportAlert(error, true);
        return error;
    }


    const seen = new Set();
    let rightAnswer = false;

    for (let iq = 0; iq < questionData.answers.length; iq++) {

        if (questionData.answers[iq].isRight == true)
            rightAnswer = true;

        // Detect invalid answer text length
        const answerText = questionData.answers[iq].text;
        if (answerText.length < aMin || answerText.length > aMax) {

            let error = translationsbe['quizAnswerLengthViolation'][lang]
                .replace('{min}', qMin).replace('{max}', qMax);

            if (reportAlert != null) reportAlert(error, true);
            return error;
        }

        // Detect duplicated answer text
        const norm = normalizeString(answerText);
        if (seen.has(norm)) {

            let error = translationsbe['quizDuplicatedAnswerText'][lang];

            if (reportAlert != null) reportAlert(error, true);
            return error;
        }

        seen.add(norm);
    }


    // The right answer must be selected
    if (!rightAnswer) {

        let error = translationsbe['quizMissingRightAnswer'][lang];

        if (reportAlert != null) reportAlert(error, true);
        return error;
    }


    // No policy violation detected
    let text = translationsbe['wellFormulatedQuestion'][lang];
    if (reportAlert != null) reportAlert(text, false);
    return null;
}


// ---------------------------------------------------------
// Add the minimum required data for the section-quiz
// according to the model policy.
// ---------------------------------------------------------
function addQuizMinimumData() {

    if (book.sections[currentSectionIndex].quiz?.questions == null)
        book.sections[currentSectionIndex].quiz = { questions: [] };

    while (book.sections[currentSectionIndex].quiz.questions.length < profile.modelPolicies.book.quizzes.questionCount.minimum) {

        var answers = [];

        for (ia = 0; ia < profile.modelPolicies.book.quizzes.answerCount.minimum; ia++)
            answers.push({ text: '', isRight: ia == 0 /* By default, the first answer is assumed to be correct */ });

        book.sections[currentSectionIndex].quiz.questions.push({ text: '', answers: answers });
    }
}


// ---------------------------------------------------------
// Create an add button displaying the specified text.
// ---------------------------------------------------------
function addQuizButton(container, text) {

    const addBtn = document.createElement('button');
    addBtn.classList.add('quiz-add-question');
    container.appendChild(addBtn);

    const addBtnImg = document.createElement('img');
    addBtnImg.src = '../images/icons8/ios-glyphs-24-004085-plus-2f7d1c80.png';
    addBtn.appendChild(addBtnImg);

    const addBtnSpan = document.createElement('span');
    addBtnSpan.style.paddingLeft = '5px';
    addBtnSpan.innerText = text;
    addBtn.appendChild(addBtnSpan);

    return addBtn;
}


// ---------------------------------------------------------
// Create the visible element for a menu option.
// ---------------------------------------------------------
function createQuizQuestionMenu(questionIndex, wrapper, opDelete, isEnabled) {

    const burgerButton = document.createElement('div');
    burgerButton.classList.add('quiz-menu-burger-button');
    burgerButton.style.zIndex = '1001';

    // Relative container (to position the menu absolutely) 
    const container = document.createElement('div');

    // Creation of the dropdown menu when the read-only mode is activated (hidden by default)
    const readModeMenu = createQuizQuestionContextMenu('quiz-menu', 'read');

    appendBookEditorMenu(burgerButton, readModeMenu, 'deleteMenu', opDelete, false, isEnabled);

    burgerButton.id = `quiz-menu-burger-menu-${questionIndex}`;

    // Toggle the menu on click of the burger button
    burgerButton.addEventListener('click', (e) => {

        e.stopPropagation();

        setQuizQuestionMenuStates(burgerButton);

        readModeMenu.style.display = readModeMenu.style.display == 'none' ? 'block' : 'none';

        if (readModeMenu.style.display == 'block') {

            currentQuizQuestionBurgerButton = burgerButton;
            currentQuizQuestionBurgerMenu = readModeMenu;

        } else {

            burgerButton.style.backgroundColor = null;
            readModeMenu.style.display = 'none';
        }
    });

    container.appendChild(burgerButton);


    const rela = document.createElement('div');
    rela.style.display = 'flex';
    rela.style.position = 'relative';
    rela.appendChild(readModeMenu);

    container.appendChild(rela);

    wrapper.appendChild(container);
}


// ---------------------------------------------------------
// Display the burger button only for the current row.
// Otherwise, all buttons are visible.
// ---------------------------------------------------------
function setQuizQuestionMenuStates(burgerButton) {

    if (currentQuizQuestionBurgerButton != null && currentQuizQuestionBurgerButton != burgerButton)
        currentQuizQuestionBurgerButton = null;

    if (currentQuizQuestionBurgerMenu != null) {
        currentQuizQuestionBurgerMenu.style.display = 'none';
        currentQuizQuestionBurgerMenu = null;
    }
}


// ---------------------------------------------------------
// Create the visible element for a menu option.
// ---------------------------------------------------------
function createQuizQuestionContextMenu(prefix, index) {

    const menu = document.createElement('div');
    menu.classList.add('menu-quiz-question-container');
    menu.style.display = 'none';
    menu.style.position = 'absolute';
    menu.style.width = '100px';
    menu.style.zIndex = '10000';
    menu.style.right = '0px';
    menu.style.marginRight = '5px';

    return menu;
}