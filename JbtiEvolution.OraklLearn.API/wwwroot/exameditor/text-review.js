// ------------------------------------------------------------------
// Analyses the reviewed exam by AI and displays only updated texts
// to the user.
// ------------------------------------------------------------------
function fillTextReviewData(reviewedData) {

    hasDisplayedReviewedText = false;

    reviewedData.questions.forEach((reviewedQuestion) => {

        const questionData = data.questions.filter(question => question.eTag == reviewedQuestion.eTag);

        if (questionData.length == 0) {

            console.warn(`Reviewed question eTag "${reviewedQuestion.eTag}" could not be found`);

        } if (questionData.length > 1) {

            console.warn(`Multiple reviewed questions found for eTag "${reviewedQuestion.eTag}"`);
            statusbarFromId('internalError', 'error');
            return;

        } else if (!questionData[0].questionWrapper) {

            console.warn(`Unset question wrapper`);

        } else {

            if (aredif(questionData[0].questionText, reviewedQuestion.questionText))
                setReviewedText(questionData[0], 'text-review-question-text', reviewedQuestion.questionText);

            if (aredif(questionData[0].phrase, reviewedQuestion.phrase))
                setReviewedText(questionData[0], 'text-review-question-phrase', reviewedQuestion.phrase);

            if (aredif(questionData[0].affirmation, reviewedQuestion.affirmation))
                setReviewedText(questionData[0], 'text-review-question-affirmation', reviewedQuestion.affirmation);

            if (aredif(questionData[0].explanation, reviewedQuestion.explanation))
                setReviewedText(questionData[0], 'text-review-question-explanation', reviewedQuestion.explanation);


            if (questionData[0].questionKind == 'choices')
                fillTextReviewChoices(reviewedQuestion, questionData[0]);
            else if (questionData[0].questionKind == 'yesno' || questionData[0].questionKind == 'select')
                fillTextReviewSelect(reviewedQuestion, questionData[0]);
            else if (questionData[0].questionKind == 'text')
                fillTextReviewTextbox(reviewedQuestion, questionData[0]);
            else if (questionData[0].questionKind == 'wordbox')
                fillTextReviewWordbox(reviewedQuestion, questionData[0]);
            else if (questionData[0].questionKind == 'finderror')
                fillTextReviewFindError(reviewedQuestion, questionData[0]);
            else if (questionData[0].questionKind == 'linelink')
                fillTextReviewLineLink(reviewedQuestion, questionData[0]);
            else if (questionData[0].questionKind == 'matrixcategory')
                fillTextReviewMatrixCategory(reviewedQuestion, questionData[0]);
            else if (questionData[0].questionKind == 'flow')
                fillTextReviewFlow(reviewedQuestion, questionData[0]);
            else if (questionData[0].questionKind == 'scrambled')
                fillTextReviewScrambled(reviewedQuestion, questionData[0]);
            else if (questionData[0].questionKind == 'intruder')
                fillTextReviewIntruder(reviewedQuestion, questionData[0]);

            hideToReviewQuestion(questionData[0]);
        }
    });


    // Displays the message depending on whether a question has been reviewed
    if (hasDisplayedReviewedText) {
        showGenericModal(translationse['reviewingResultTitle'][lang], translationse['reviewingResultText'][lang]);

        // Applies the filter only to reviewed questions
        filterReviewEditor(null);
        menuFilterReviewEditor('reviewed');
    } else {
        filterReviewEditor(null);
        showGenericModal(translationse['reviewingResultTitle'][lang], translationse['reviewingNoResultText'][lang]);
    }
}


// ----------------------------------------------------------
// Updates UI that a question review request is/not running.
// Starts the transaction monitoring if active.
// ----------------------------------------------------------
var reviewingIntervalId = 0;
function setReviewingEnabled(enabled) {

    document.getElementById('btn-text-review').style.backgroundColor = enabled ? '#9E5926' : null;

    if (enabled)
        startReviewingMonitor();
}


function resetReviewedStates() {

    data.questions.forEach(question => { question.questionIndexNoContainer.style.backgroundColor = null; });
}


// ------------------------------------------------------------------
// Adds the AI generated text replacement element to the container,
// with click, context menu, and mobile long-press actions.
// ------------------------------------------------------------------
function addTextReplacement(questionData, textContainer, input, id, editedPromise) {

    const text = document.createElement('div');
    text.classList.add('review-text-container');
    text.id = id;
    text.style.display = 'none';
    text.style.backgroundColor = '#FFFFE0';
    text.style.borderRadius = '5px';
    text.style.marginBottom = '15px';
    text.style.width = 'calc(100% - 2px)';
    text.style.boxShadow = '2px 1px 2px #D9D9BE';
    text.style.boxSizing = 'border-box';
    text.style.paddingLeft = '5px';
    text.style.paddingRight = '5px';
    text.style.cursor = "url('../images/icons8/id-166-size-20-color-000000-dc1c20c3.png'), pointer";
    textContainer.appendChild(text);

    const newText = document.createElement('span');
    newText.id = `${id}-text`;
    newText.style.fontSize = '15px';
    text.appendChild(newText);

    // Hide function remains the same
    function hide() {
        questionData.reviewedCount -= 1;

        if (questionData.reviewedCount === 0) {
            questionData.questionIndexNoContainer.style.backgroundColor = null;
            hideToReviewQuestion(questionData);
        }
    }

    // Shared actions for normal press vs. long press
    function doNormalPressAction() {
        input.value = newText.innerText;
        editedPromise(input.value);
        text.style.display = 'none';
        hide();
    }

    function doLongPressAction() {
        text.style.display = 'none';
        hide();
    }

    // Mobile: Tap + Long Press
    if (getDeviceType() == 'Android' || getDeviceType() == 'iOS') {

        let startTime = 0;

        text.addEventListener('touchstart', (e) => {

            e.preventDefault();
            startTime = Date.now();
        });

        text.addEventListener('touchend', (e) => {

            e.preventDefault();

            if ((Date.now() - startTime) > 800)
                doLongPressAction();
            else
                doNormalPressAction();
        });

    } else {

        // Desktop: Click + Right-Click

        text.addEventListener('click', () => {
            doNormalPressAction();
        });

        text.addEventListener('contextmenu', (e) => {
            e.preventDefault();
            doLongPressAction();
        });
    }

    return text;
}


// ------------------------------------------------------------------
// Displays the reviewed text by AI
// ------------------------------------------------------------------
var hasDisplayedReviewedText = false;
function setReviewedText(questionData, id, text) {

    hasDisplayedReviewedText = true;

    questionData.questionIndexNoContainer.style.backgroundColor = '#FFFFE0';
    questionData.reviewedCount = questionData.reviewedCount + 1;

    // Container > displays it!
    const reviewContainer = questionData.questionWrapper.querySelector(`[id="${id}"]`);

    if (!reviewContainer) {
        console.warn(`${questionData.questionKind}: missing reviewed container element "${id}"`);
        return;
    }

    reviewContainer.style.display = 'block';


    // Text > sets value
    let textId = `[id="${id}-text"]`;
    const reviewText = questionData.questionWrapper.querySelector(textId);

    if (!reviewText) {
        console.warn(`${questionData.questionKind}: missing reviewed text element "${textId}"`);
        return;
    }

    reviewText.innerText = text;
}


// ------------------------------------------------------------------
// Checks if any question has pending reviewed text to apply.
// ------------------------------------------------------------------
function existsReviewedQuestion() {

    return data.questions.some(questionData => questionData.reviewedCount > 0);
}


// ------------------------------------------------------------------
// The user does not want to wait for the server response. 
// Stop monitoring the transaction for the active request.
// Disable notifications on the page.
// ------------------------------------------------------------------
async function resetReviewingTransaction() {

    stopReviewingMonitor();
    data.reviewingTransactionId = null;
    setReviewingEnabled(data.reviewingTransactionId != null);
    setCache();

    showGenericModal(translationse['reviewingCanceledTitle'][lang],
        translationse['reviewingCanceledText'][lang]);
}