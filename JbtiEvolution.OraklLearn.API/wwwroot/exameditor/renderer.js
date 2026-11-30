window.addEventListener("load", function () {

    // Chargement de la structure de données de l'examen
    (async () => {

        // To address performance issues, globalize elements for repeated
        g_elements.statusText = document.getElementById('status-text');
        g_elements.questionsAlert = document.getElementById('questions-global-alert');
        g_elements.chaptersAlert = document.getElementById('chapters-global-alert');
        g_elements.editingAlert = document.getElementById('editing-global-alert');
        g_elements.toReviewAlert = document.getElementById('toreview-global-alert');
        g_elements.toReviewAlert.innerText = translationse['toReviewAlert'][lang];
        g_elements.sessionAlert = document.getElementById('session-alert');
        g_elements.filteredAlert = document.getElementById('filtered-global-alert');
        g_elements.filteredAlert.innerText = translationse['alertFiltered'][lang];

        document.title = translationse['examEditor'][lang];

        updateToolBarStates();
        await loadSchemas();
        switchLanguage();
        buildTopMenu('exameditor');
        showSmallScreenEditorWarning();
        updateStateBarAlerts();

        // Prefer to load an exam specified in the URL
        const eid = new URLSearchParams(window.location.search).get("eid");
        if (eid) {

            await loadExam(eid);

        } else if (await getCache()) {

            loadView();
            updateToolBarStates();

            g_elements.statusText.style.backgroundColor = '#ccc';
            g_elements.statusText.innerText = translationse['statusbarReady'][lang];
        }

        initializeContentHistory();
    })();
});


// -----------------------------------------------------------------------
// Create the question user-view for all questions
// -----------------------------------------------------------------------
function renderQuestionsEditor(questions, ignoreQuestionNo) {

    const formNo = document.getElementById('examFormNo');
    const formQuestions = document.getElementById('examFormQuestions');

    questions.forEach((questionData) => {

        // Keep the identity stable when the editor is rendered again. Older
        // exams may not have an eTag yet, so initialize it lazily.
        if (!questionData.eTag)
            questionData.eTag = generateTimeETag();
        questionInternalIndex++;

        // Used to determine how many reviewed texts are displayed. If no reviewed 
        // text is displayed, the question number on the left side of the screen remains yellow.
        questionData.reviewedCount = 0;

        const schema = schemas.questions.find(obj => obj["kind"] === questionData.questionKind);

        // Set default control values
        if (!questionData.hasOwnProperty('muted')) questionData.muted = false;
        if (!questionData.hasOwnProperty('flagged')) questionData.flagged = false;
        if (!questionData.hasOwnProperty('toReview')) questionData.toReview = false;

        questionData.displayed = true; // Used by filtering options


        // Buil UI
        const qWrapper = document.createElement('div');
        qWrapper.classList.add('questionWrapper', 'text');
        qWrapper.setAttribute('data-id', `question-${questionInternalIndex}`);
        qWrapper.style.marginTop = '0px';
        qWrapper.style.marginBottom = '10px';
        qWrapper.style.marginRight = '5px';
        questionData.questionWrapper = qWrapper;


        // Affichage du texte de la question
        const questionDiv = document.createElement('div');
        questionDiv.classList.add('question', 'text');
        questionDiv.style.alignItems = 'flex-start';
        questionDiv.style.display = 'flex';

        const questionNumDiv = document.createElement('div');
        questionNumDiv.innerText = `${questionData.index}.`;
        questionNumDiv.classList.add('question-number');
        questionNumDiv.classList.add('text');
        questionDiv.appendChild(questionNumDiv);
        questionData.questionNumDiv = questionNumDiv;

        const kindTitle = document.createElement('span');
        kindTitle.style.paddingBottom = '3px';
        kindTitle.style.fontSize = '18px';
        kindTitle.classList.add('text');
        questionDiv.appendChild(kindTitle);


        // Créaton du menu des options pour la question
        optionsContainer = createEditorMenuQuestions(questionData, qWrapper);
        questionDiv.appendChild(optionsContainer);

        // Ajout final à qWrapper et au formulaire
        qWrapper.appendChild(questionDiv);
        formQuestions.appendChild(qWrapper);

        renderQuestionText(questionData, qWrapper);
        renderQuestionPhrase(questionData, qWrapper, schema);
        renderQuestionAffirmation(questionData, qWrapper, schema);


        // Render the challenge zone (choices)
        if (questionData.questionKind === 'choices')
            createQuestionChoicesEditor(questionData, qWrapper, questionInternalIndex, kindTitle);
        else if (questionData.questionKind === 'yesno' || questionData.questionKind === 'select')
            createQuestionSelectEditor(questionData, qWrapper, questionInternalIndex, kindTitle);
        else if (questionData.questionKind === 'text')
            createQuestionTextboxEditor(questionData, qWrapper, questionInternalIndex, kindTitle);
        else if (questionData.questionKind === 'wordbox')
            createQuestionWordboxEditor(questionData, qWrapper, questionInternalIndex, kindTitle);
        else if (questionData.questionKind === 'finderror')
            createQuestionFindErrorEditor(questionData, qWrapper, questionInternalIndex, kindTitle);
        else if (questionData.questionKind === 'linelink')
            createQuestionLineLinkEditor(questionData, qWrapper, questionInternalIndex, kindTitle);
        else if (questionData.questionKind === 'matrixcategory')
            createQuestionMatrixCategoryEditor(questionData, qWrapper, questionInternalIndex, kindTitle);
        else if (questionData.questionKind === 'flow')
            createQuestionFlowEditor(questionData, qWrapper, questionInternalIndex, kindTitle);
        else if (questionData.questionKind === 'scrambled')
            createQuestionScrambledEditor(questionData, qWrapper, questionInternalIndex, kindTitle);
        else if (questionData.questionKind === 'intruder')
            createQuestionIntruderEditor(questionData, qWrapper, questionInternalIndex, kindTitle);
        else {
            const unknownDiv = document.createElement('div');
            unknownDiv.setAttribute('data-id', `question-unknown`);
            unknownDiv.style.fontSize = '22px';
            unknownDiv.style.fontWeight = 'bold';
            unknownDiv.style.color = 'red'
            unknownDiv.innerText = translations['unkownQuestionType'][lang];
            qWrapper.appendChild(unknownDiv);
        }

        renderQuestionExplanation(questionData, qWrapper, schema);
        renderQuestionChapterIndex(questionData, qWrapper, schema);
        renderQuestionNotifications(questionData, qWrapper);

        if (!ignoreQuestionNo)
            appendQuestionNo(formNo, questionData);

        if (questionData.flagged == true) showQuestionFlagEditor(questionData);
        if (questionData.muted == true) showMutedQuestion(questionData);
        if (questionData.toReview == true) showToReviewQuestion(questionData);

        applyQuestionDataPolicy(questionData, questionInternalIndex);

        if (!ignoreQuestionNo)
            incrementQuestionKindCount(questionData.questionKind);
    });


    // Panel displayed when no question is shown after applying a filter
    formQuestions.appendChild(createEditorNoQuestionDiv());

    window.scrollTo(0, 0);

    updateStateBarAlerts();
    markEditorSaved();
}


// ----------------------------------------------------------
// Render visuals for the question notifications area
// ----------------------------------------------------------
function renderQuestionNotifications(questionData, qWrapper) {

    const notifications = document.createElement('div');

    notifications.setAttribute('data-id', `notifications`);
    notifications.style.marginTop = '10px';
    notifications.style.color = '#aa0000';
    notifications.style.fontWeight = 'normal';
    notifications.style.backgroundColor = '#eee';
    notifications.style.marginLeft = '-10px';
    notifications.style.marginRight = '-10px';
    notifications.style.marginBottom = '-12px';
    notifications.style.padding = '5px 5px 10px 5px';

    qWrapper.appendChild(notifications);
    questionData.notificationsDiv = notifications;
}


// ----------------------------------------------------------
// Render input control for a question-chapter-index
// ----------------------------------------------------------
function renderQuestionChapterIndex(questionData, qWrapper, schema) {

    if (schema.chapterIndex != null) {

        const chapterHeaderDiv = document.createElement('div');
        chapterHeaderDiv.classList.add('editLabel');
        chapterHeaderDiv.classList.add("text");
        chapterHeaderDiv.style.fontSize = qWrapper.style.fontSize;
        chapterHeaderDiv.innerText = "Chapitre";
        chapterHeaderDiv.style.marginTop = '10px';
        qWrapper.appendChild(chapterHeaderDiv);

        const chapterDiv = document.createElement('input');
        chapterDiv.setAttribute('data-id', `question-chapterindex`);
        chapterDiv.type = 'number';
        chapterDiv.min = '0';
        chapterDiv.step = '1';
        chapterDiv.inputMode = 'numeric';
        chapterDiv.setAttribute('inputmode', 'numeric');
        chapterDiv.pattern = '[0-9]*';
        chapterDiv.classList.add("text");
        chapterDiv.classList.add("editInput");
        chapterDiv.style.fontSize = qWrapper.style.fontSize;
        chapterDiv.style.width = '50px';
        chapterDiv.value = questionData.chapterIndex;
        chapterDiv.addEventListener('input', (e) => {
            e.target.value = e.target.value.replace(/\D/g, '');
            questionData.chapterIndex = e.target.value;
            updateQuestionPolicyCompliance(questionData, questionInternalIndex);
            markEditorModified();
        });
        chapterDiv.addEventListener('keydown', (e) => {
            if (e.key === '-' || e.key === '+' || e.key === '.' || e.key.toLowerCase() === 'e')
                e.preventDefault();
        });

        qWrapper.appendChild(chapterDiv);
    }
}


// ----------------------------------------------------------
// Render the input for the question text
// ----------------------------------------------------------
function renderQuestionText(questionData, qWrapper) {

    // Render input controls before the challenge zone (choices)
    const questionHeader = document.createElement('div');
    questionHeader.classList.add('editLabel');
    questionHeader.classList.add("text");
    questionHeader.style.fontSize = qWrapper.style.fontSize;
    questionHeader.style.marginTop = '15px';
    questionHeader.innerText = translationse['question'][lang];
    qWrapper.appendChild(questionHeader);

    const container = document.createElement('div');
    qWrapper.appendChild(container);

    var updateValue = (value) => {
        questionData.questionText = value.trim();
        updateQuestionPolicyCompliance(questionData, questionInternalIndex);
        markEditorModified();
    }

    const questionText = document.createElement('textarea');
    questionText.rows = '3';
    questionText.classList.add("text");
    questionText.innerText = questionData.questionText;
    questionText.placeholder = translationse['questionMandatory'][lang];
    questionText.style.paddingBottom = '3px';
    questionText.classList.add("editTextArea");
    questionText.addEventListener('input', (e) => {
        updateValue(e.target.value);
        markQuestionToReview(questionData);
    });
    container.appendChild(questionText);

    addTextReplacement(questionData, container, questionText,
        'text-review-question-text', updateValue);
}


// ----------------------------------------------------------
// Render input control for a question-phrase
// ----------------------------------------------------------
function renderQuestionPhrase(questionData, qWrapper, schema) {

    if (schema.phrase != null) {

        const phraseHeaderDiv = document.createElement('div');
        phraseHeaderDiv.setAttribute('data-id', 'question-phrase-container');
        phraseHeaderDiv.classList.add('editLabel');
        phraseHeaderDiv.classList.add("text");
        phraseHeaderDiv.style.fontSize = qWrapper.style.fontSize;
        phraseHeaderDiv.innerText = translationse['phrase'][lang];
        qWrapper.appendChild(phraseHeaderDiv);

        const container = document.createElement('div');
        container.id = 'question-phrase-text-container';

        qWrapper.appendChild(container);

        var updateValue = (value) => {
            questionData.phrase = value.trim();
            updateQuestionPolicyCompliance(questionData, questionInternalIndex);
            markEditorModified();
        }

        const phraseText = document.createElement('textarea');
        phraseText.setAttribute('data-id', `question-phrase`);
        phraseText.value = removeEndingPeriod(questionData.phrase);
        phraseText.classList.add("text");
        phraseText.classList.add("editTextArea");
        phraseText.placeholder = translationse['writePhrase'][lang];
        phraseText.rows = '3';
        phraseText.style.fontSize = qWrapper.style.fontSize;
        phraseText.addEventListener('input', (e) => {
            updateValue(e.target.value);
            markQuestionToReview(questionData);
        });

        container.appendChild(phraseText);

        addTextReplacement(questionData, container, phraseText,
            'text-review-question-phrase', updateValue);
    }
}


// ----------------------------------------------------------
// Render input control for a question-affirmation
// ----------------------------------------------------------
function renderQuestionAffirmation(questionData, qWrapper, schema) {

    if (schema.affirmation != null) {

        const affirmationHeaderDiv = document.createElement('div');
        affirmationHeaderDiv.setAttribute('data-id', `question-affirmation-label`);
        affirmationHeaderDiv.classList.add('editLabel');
        affirmationHeaderDiv.classList.add("text");
        affirmationHeaderDiv.style.fontSize = qWrapper.style.fontSize;
        affirmationHeaderDiv.innerText = translationse['statement'][lang];
        qWrapper.appendChild(affirmationHeaderDiv);

        const container = document.createElement('div');
        qWrapper.appendChild(container);

        var updateValue = (value) => {
            questionData.affirmation = value.trim();
            updateQuestionPolicyCompliance(questionData, questionInternalIndex);
            markEditorModified();
        }

        const affirmationText = document.createElement('textarea');
        affirmationText.setAttribute('data-id', `question-affirmation`);
        affirmationText.value = removeEndingPeriod(questionData.affirmation);
        affirmationText.classList.add("text");
        affirmationText.classList.add("editTextArea");
        affirmationText.placeholder = translationse['writeStatement'][lang];
        affirmationText.rows = '3';
        affirmationText.style.fontSize = qWrapper.style.fontSize;
        affirmationText.addEventListener('input', (e) => {
            updateValue(e.target.value);
            markQuestionToReview(questionData);
        });

        container.appendChild(affirmationText);

        addTextReplacement(questionData, container, affirmationText,
            'text-review-question-affirmation', updateValue);
    }
}


// ----------------------------------------------------------
// Render input the input control for the answer explanation
// ----------------------------------------------------------
function renderQuestionExplanation(questionData, qWrapper, schema) {

    if (schema.explanation != null) {

        const explainationHeaderDiv = document.createElement('div');
        explainationHeaderDiv.classList.add('editLabel');
        explainationHeaderDiv.classList.add("text");
        explainationHeaderDiv.style.fontSize = qWrapper.style.fontSize;
        explainationHeaderDiv.style.marginTop = '15px';
        explainationHeaderDiv.innerText = translationse['explanation'][lang];
        qWrapper.appendChild(explainationHeaderDiv);

        const container = document.createElement('div');
        qWrapper.appendChild(container);

        var updateValue = (value) => {
            questionData.explanation = value.trim();
            updateQuestionPolicyCompliance(questionData, questionInternalIndex);
            markEditorModified();
        }

        const explanationText = document.createElement('textarea');
        explanationText.setAttribute('data-id', `question-explanation`);
        explanationText.value = removeEndingPeriod(questionData.explanation);
        explanationText.classList.add("text");
        explanationText.classList.add("editTextArea");
        explanationText.placeholder = translationse['explanationMandatory'][lang];
        explanationText.rows = '3';
        explanationText.style.fontSize = qWrapper.style.fontSize;
        explanationText.addEventListener('input', (e) => {
            updateValue(e.target.value);
            markQuestionToReview(questionData);
        });

        container.appendChild(explanationText);

        addTextReplacement(questionData, container, explanationText,
            'text-review-question-explanation', updateValue);
    }
}


// ----------------------------------------------------------
// Appends the question number to question-numbers list
// ----------------------------------------------------------
function appendQuestionNo(parent, questionData) {

    const container = document.createElement('div');
    container.setAttribute('data-id', `question-no-${questionData.index - 1}`);
    container.classList.add('notificationLine');
    container.style.display = 'flex';
    container.style.alignItems = 'center';
    container.style.justifyContent = 'right';
    container.addEventListener('click', () => {

        parent = document.getElementById('examFormQuestions')

        if (questionData.displayed == true)
            focusDiv(questionData.questionWrapper, parent)
    });
    questionData.questionIndexNoContainer = container;


    // Text
    const text = document.createElement('div');
    text.innerText = questionData.index;
    container.appendChild(text);
    questionData.questionIndexNoDiv = text


    // Color
    const color = document.createElement('div');
    color.style.marginLeft = '3px';
    color.style.marginRight = '1px';
    color.style.width = '10px';
    color.style.height = '10px';
    color.style.borderRadius = '5px';
    container.appendChild(color);


    parent.appendChild(container);

    questionData.questionIndexDiv = color;
    questionData.questionIndexParent = container;
}


// ----------------------------------------------------------
// Scrolls the parent container to bring the specified
// child element into view.
// ----------------------------------------------------------
function focusDiv(child, parent) {

    parent.scrollTop = getYPosition(child, parent);
}


// ----------------------------------------------------------
// Calculates the Y position of a child element relative to 
// a container's scrollable area. 
// child: The child element whose position needs to be calculated.
// container: The container element within which the position 
// is relative.
// ----------------------------------------------------------
function getYPosition(child, container) {

    if (child && container) {
        const childRect = child.getBoundingClientRect();
        const containerRect = container.getBoundingClientRect();

        // Calculate Y position relative to the container, considering its scroll offset
        const relativeY = childRect.top - containerRect.top + container.scrollTop;

        return relativeY;
    }

    return null; // Return null if either element doesn't exist
}


// ----------------------------------------------------------
// Creates and returns a 'no question' panel with a message
// and a button to reset filters.
// ----------------------------------------------------------
function createEditorNoQuestionDiv() {

    // Panel displayed when no question is displayed
    const noQuestion = document.createElement('div');
    noQuestion.classList.add('noQuestion');
    noQuestion.id = 'noQuestion';
    noQuestion.addEventListener('click', () => hideMenusEditor());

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
    resetFilter.addEventListener('click', () => menuFilterReviewEditor(null));
    noQuestion.appendChild(resetFilter);

    return noQuestion;
}


// ----------------------------------------------------------
// Load an exam to the editing view
// ----------------------------------------------------------
function loadView() {

    document.title = `[${translationse['exam'][lang]}] ${data.title}`;

    // Clear the question-no content
    document.getElementById('examFormNo').innerHTML = '';

    currentViewMode = 'exam';
    questionInternalIndex = 0;
    edited = false;
    g_elements.toReviewAlert.style.display = 'none';

    toggleView(false);
}


// ----------------------------------------------------------
// Toggle between the view and editor modes when the user 
// selects the option from the menu.
// ----------------------------------------------------------
function menuToggleView() {

    if (data.reviewingTransactionId != null) {
        statusbarFromId('featureNotPermitteExamMode', 'warning');
        return;
    }

    if (existsReviewedQuestion()) {
        statusbarFromId('toggleViewNotPermittedPendingReviewed', 'warning');
        return;
    }

    menuFilterReviewEditor(null);
    toggleView();
}


// ----------------------------------------------------------
// Swap the current view between Questions-Editor <-> Exam-Viewer
// ----------------------------------------------------------
var currentViewMode = 'exam';
function toggleView(ignoreQuestionNo = true) {

    if (data == null) return;

    if (currentViewMode == 'editor') {

        document.getElementById('examFormQuestions').innerHTML = '';
        document.getElementById('examQuestionKinds').style.display = 'none';

        renderQuestionsExam();


        // Replace the reset filter button displayed when no question is displayed.
        // Replace because, the viewer-event must be removed.
        const resetFilter1 = document.getElementById('noQuestionButton');
        const resetFilter2 = resetFilter1.cloneNode(true);
        resetFilter1.parentNode.replaceChild(resetFilter2, resetFilter1);
        resetFilter2.addEventListener('click', () => menuFilterReviewEditor(null));
        resetFilter1.replaceWith(resetFilter2);


        // Add style to each question to adjust them with the editor view
        const form = document.getElementById('examFormQuestions');
        for (let child of form.children) {
            child.style.marginRight = '5px';
            child.style.marginTop = '0px';
            child.style.marginBottom = '5px';
        }

        currentViewMode = 'exam';
        statusbarFromId('statusbarExamViewActivated');

    } else {

        fillQuestionKindList();

        document.getElementById('examFormQuestions').innerHTML = '';
        document.getElementById('examQuestionKinds').style.display = 'block';

        renderQuestionsEditor(data.questions, ignoreQuestionNo);

        currentViewMode = 'editor';
        statusbarFromId('statusbarExamEditingActivated');
    }

    resetReviewedStates(); // Removes alert color on the question numbers bar
}


// ----------------------------------------------------------
// Displays the load-exam popup
// ----------------------------------------------------------
async function loadExamModal() {

    if (await getExams()) {

        function normalizeString(str) {
            return str.normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase();
        }

        const examList = document.getElementById('openExamList');
        examList.innerHTML = ''; // clear

        const collectionContainer = document.createElement('div');
        collectionContainer.classList.add('collection-Container');

        const collectionItem = document.createElement('div');


        // Add search bar
        const searchLabel = document.createElement('div');
        searchLabel.innerText = translationse['filter'][lang];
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

        exams.items.forEach(item => {

            const rowContainer = document.createElement('div');
            rowContainer.classList.add('collection-item-holder');
            rowContainer.style.marginBottom = '10px';
            rowContainer.style.cursor = 'pointer';
            rowContainer.addEventListener('click', () => loadExam(item.bid));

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
            editedAlert.innerText = translationse['warningExamModified'][lang];
            editedAlert.style.backgroundColor = '#D87700';
            editedAlert.style.borderRadius = '5px';
            editedAlert.style.color = 'white';
            editedAlert.style.marginTop = '10px';
            editedAlert.style.padding = '5px';
            collectionContainer.appendChild(editedAlert);
        }

        examList.appendChild(collectionContainer);

        const modal = document.getElementById('openExamModal');
        modal.style.display = 'block';
    }
}


// ----------------------------------------------------------
// Hide/Cancel the load-exam popup
// ----------------------------------------------------------
async function hideLoadExamModal() {

    const modal = document.getElementById('openExamModal');
    modal.style.display = 'none';
}
