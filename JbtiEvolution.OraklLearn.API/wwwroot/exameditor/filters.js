// ----------------------------------------------------------
// After a question is deleted, display the 'no-question' 
// message if no questions remain.
// ----------------------------------------------------------
function updateFilterPanel() {

    if (lastReviewFilterMode != null) {

        let atLeastOne = data.questions.some(questionData => questionData.questionWrapper.style.display != 'none');
        console.log('atLeastOne=' + atLeastOne);
        setDisplayNoQuestionPanel(atLeastOne, lastReviewFilterMode);
    }
}


// ----------------------------------------------------------
// Applies the filter according to the mode
// ----------------------------------------------------------
function filterReviewEditor(mode) {

    console.log(`Incorrect filter fire (editor) [mode=${mode}]`);


    // Si mode est null, on release le filtre.
    // Si mode == au last, ceci revient à dire que l'on veut le désactiver.
    if (mode == null)
        mode = lastReviewFilterMode;


    // Reset the question type icon state
    // Activate only the mode type
    if (mode != null && mode.startsWith('kind-') && lastReviewFilterMode != mode) {
        setQuestionKindFilterActive(mode.replace('kind-', ''));
    } else {
        // In the same mode as the previous one, reset the filter
        setQuestionKindFilterActive(null);
    }


    let atLeastOne = false;
    let isFiltered = false;

    data.questions.forEach((questionData) => {

        const wrapper = questionData.questionWrapper;
        let flag = wrapper.getAttribute('data-user-flag');

        if (lastReviewFilterMode == mode) {

            atLeastOne = true;
            wrapper.style.display = null; // Resets the filter

        } else if ((mode == 'correct' && questionData.policyCompliance == true) ||
            (mode == 'incorrect' && questionData.policyCompliance == false)) {

            atLeastOne = true;
            wrapper.style.display = null;
            isFiltered = true;

        } else if ((mode == 'flagged') && (flag == 'yes')) {

            atLeastOne = true;
            wrapper.style.display = null;
            isFiltered = true;

        } else if (mode == 'muted' && questionData.muted == true) {

            atLeastOne = true;
            wrapper.style.display = null;
            isFiltered = true;

        } else if (mode == 'toreview' && questionData.toReview == true) {

            atLeastOne = true;
            wrapper.style.display = null;
            isFiltered = true;

        } else if (mode == 'remark' && questionData.policyHasRemark == true) {

            atLeastOne = true;
            wrapper.style.display = null;
            isFiltered = true;

        } else if (mode == `kind-${questionData.questionKind}`) {

            atLeastOne = true;
            wrapper.style.display = null;
            isFiltered = true;

        } else if (mode == 'reset') {

            wrapper.style.display = null;

        } else if (mode == 'reviewed' && questionData.reviewedCount > 0) {

            atLeastOne = true;
            wrapper.style.display = null;
            isFiltered = true;

        } else {

            wrapper.style.display = 'none';
        }

        questionData.displayed = wrapper.style.display != 'none';
        updateQuestionPolicyCompliance(questionData);
    });

    console.log(`At least one question has been filtered: ${atLeastOne}`);

    setDisplayNoQuestionPanel(atLeastOne, mode);

    if (lastReviewFilterMode == mode) {
        lastReviewFilterMode = null;
        statusbarFromId('statusbarFilterReleased');
    } else {
        lastReviewFilterMode = mode;
        statusbarFromId('statusbarFilterApplied');
    }


    const btnFilters = document.getElementById('btn-filters');
    btnFilters.setAttribute('data-activated', isFiltered);

    // Displays the list from the begginning
    const list = document.getElementById('examFormQuestions');
    list.scrollTo(0, 0);

    g_elements.filteredAlert.style.display = lastReviewFilterMode != null ? 'block' : 'none';

    return lastReviewFilterMode;
}


// ----------------------------------------------------------
// Displays or hides the 'no-question' message based on the 
// value of the 'hide' boolean.
// ----------------------------------------------------------
function setDisplayNoQuestionPanel(hide, mode) {

    // Display the 'no-question' at the beginning of the list
    const noQuestion = document.getElementById('noQuestion');
    const examForm = document.getElementById('examFormQuestions');
    examForm.removeChild(noQuestion);
    examForm.insertBefore(noQuestion, examForm.firstChild);

    const noQuestionText = document.getElementById('noQuestionText');

    if (hide) {
        noQuestion.style.display = 'none';
        return;
    }

    if (mode == 'correct')
        noQuestionText.innerText = translations['noQuestionCorrect'][lang];
    else if (mode == 'incorrect')
        noQuestionText.innerText = translations['noQuestionIncorrect'][lang];
    else if (mode == 'flagged')
        noQuestionText.innerText = translations['noQuestionFlagged'][lang];
    else if (mode == 'muted')
        noQuestionText.innerText = translations['noQuestionMuted'][lang];
    else if (mode == 'remark')
        noQuestionText.innerText = translations['noQuestionRemark'][lang];
    else if (mode == 'reviewed')
        noQuestionText.innerText = translationse['noQuestionReviewed'][lang];

    else if (mode.startsWith('kind-')) {
        let langId = questionKindList.filter(qkl => qkl.kind == mode.replace('kind-', ''))[0]?.headerId;
        let header = translationse[langId][lang];
        noQuestionText.innerText = translations['noQuestionKind'][lang].replace('{kind}', header);
    }

    noQuestion.style.display = 'block';
}