// ----------------------------------------------------------
// Loads all question-schema definitions
// ----------------------------------------------------------
async function loadSchemas() {

    try {
        statusbarFromId('statusbarLoadingSchemas');
        var response = await fetch(`/examgenerator/schemas`, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.ok) {
            schemas = await response.json();
        } else if (response.status == '401') {
            checkAccessToken();
            return;
        } else if (translationse.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            return;
        } else {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            return;
        }

        setQuestionSchemaLanguages(schemas);
        updateToolBarStates();

        statusbarFromId('statusbarLoadedSchemas');
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Displays the review modified text
// ----------------------------------------------------------
async function reviewExamModal() {

    if (data.reviewingTransactionId != null) {
        resetReviewingTransaction();
        return;
    }

    if (currentViewMode == 'exam') {
        statusbarFromId('featureNotPermitteExamMode', 'warning');
        return;
    }

    const errorCount = data.questions.filter(question => question.toReview === true && question.policyHasError).length;
    if (errorCount > 0) {
        statusbarFromId('questionsContainError', 'error');
        return;
    }

    const count = data.questions.filter(question => question.toReview === true).length;

    document.getElementById('reviewQuestionCounts').innerText = translationse['reviewQuestionCounts'][lang]
        .replace('{count}', count);

    document.getElementById('btnConfirmReview').style.display = count > 0 ? null : 'none';

    const modal = document.getElementById('reviewModal');
    modal.style.display = 'block';
}


// ----------------------------------------------------------
// Hide/Cancel the question review popup
// ----------------------------------------------------------
async function hideReviewExamModal() {

    document.getElementById('reviewModal').style.display = 'none';
}


// ----------------------------------------------------------
// Submits the question-review request
// ----------------------------------------------------------
async function confirmReviewExamModal() {

    try {
        document.getElementById('reviewModal').style.display = 'none';

        var questions = data.questions.filter(questionData => questionData.toReview);


        const body = {
            language: data.language,
            questions: []
        };

        questions.forEach((question, questionIndex) =>
            body.questions.push(exportQuestion(question, questionIndex + 1, true)));


        // Sending the request
        statusbarFromId('statusbarReviewingSending');
        var response = await fetch('/exameditor/review', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            },
            body: JSON.stringify(body)
        });


        if (response.ok) {

            const result = await response.json();
            data.reviewingTransactionId = result.transactionId;

            setReviewingEnabled(true);
            setCache();

            statusbarFromId('statusbarReviewingSent');

        } else if (response.status == '400') {

            console.warn(await response.json());
            statusbarFromId('reviewValidationError', 'error');
            return;

        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationse.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            return;
        } else {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            return;
        }
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Gets the transaction state of the question-review request
// ----------------------------------------------------------
async function getReviewExamState() {

    try {
        stopReviewingMonitor();
        console.log(translationse['getReviewExamState'][lang]);
        var response = await fetch(`/exameditor/review/state?t=${data.reviewingTransactionId}`, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.status == '404') {
            statusbarFromId('transactionNotFound');
            resetReviewingTransaction();
            return;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (!response.ok && translationse.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            resetReviewingTransaction();
            return;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            resetReviewingTransaction();
            return;
        }

        var transaction = await response.json();

        if (transaction.state == 'Completed' || transaction.state == 'Error') {
            resetReviewingTransaction();
        }

        if (transaction.state == 'Completed') {

            console.log('review exam transaction completed');
            statusbarFromId('getReviewExamStateCompleted');
            fillTextReviewData(transaction);

        } else if (transaction.state == 'Error') {
            statusbarFromId('getReviewExamStateFailed', 'error');
        } else {
            startReviewingMonitor();
        }
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Loads an exam structure from the service api
// ----------------------------------------------------------
async function loadExam(eid, expectedVersion) {

    try {
        hideLoadExamModal();
        statusbarFromId('statusbarLoadingExam');
        var response = await fetch(`/exameditor/exam/${eid}`, {
            method: 'GET',
            cache: expectedVersion == null ? 'default' : 'no-store',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.ok) {

            const loadedExam = await response.json();

            if (expectedVersion != null && loadedExam.version !== expectedVersion)
                throw new Error(`Expected exam version ${expectedVersion}, received ${loadedExam.version}.`);

            data = loadedExam;
            data.reviewingTransactionId = null; // default
            setReviewingEnabled(false);
            setCache();
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationse.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            return false;
        } else {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            return false;
        }

        loadView();
        updateToolBarStates();

        statusbarFromId('statusbarLoadedExam');
        return true;
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
        return false;
    }
}


// ----------------------------------------------------------
// Saves the exam structure to the service api
// ----------------------------------------------------------
async function saveExam() {

    try {
        // Validating the exam
        if (data == null) return;

        if (!edited) {
            statusbarFromId('statusbarSavingNotEdited', 'warning');
            return;
        }

        if (data.questions.some(q => q.policyHasError)) {
            statusbarFromId('statusbarSavingExamHasError', 'error');
            return;
        }

        let body = exportData(data.questions, true);

        // Saving the exam
        statusbarFromId('statusbarSavingExam');
        var response = await fetch('/exameditor/exam', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            },
            body: JSON.stringify(body)
        });

        if (response.ok) {

            // Exam is saved
            data.version = data.version + 1;
            markEditorSaved();

            if (data.questions.some(q => q.policyHasRemark && !q.muted))
                statusbarFromId('statusbarSavedExamHasRemark', 'warning');
            else
                statusbarFromId('statusbarSavedExam');

            setCache();
            return;

        } else if (response.status == '401') {
            checkAccessToken();
        } else if (response.status == '400') {

            let income = await response.json();

            if (income.message?.length > 0) {

                console.error(income);

                if (income.message?.includes('BadDataVersion') == true)
                    statusbarFromId('statusbarBadDataVersion', 'error');
                else
                    statusbarFromId('statusbarSavingExamFailed', 'error');

                return;
            }

        } else if (translationse.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            return;
        } else {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            return;
        }
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Gets all exams from the user's collection
// ----------------------------------------------------------
async function getExams() {

    statusbarFromId('statusbarLoadingExamList');
    try {

        var response = await fetch('/exameditor/exams', {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.status == '404') {
            statusbarFromId('statusbarExamListNotFound');
            return false;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (!response.ok && translationse.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            return false;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            return false;
        }

        exams = await response.json();
        statusbarFromId('statusbarExamListLoaded');
        return true;
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
        return false;
    }
}


// ----------------------------------------------------------
// Load the session user-data from the remote service
// ----------------------------------------------------------
async function getCache() {

    statusbarFromId('statusbarCacheLoading');
    try {

        var response = await fetch('/exameditor/cache', {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.status == '404') {
            statusbarFromId('statusbarCacheNotFound');
            return false;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (!response.ok && translationse.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            return false;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            return false;
        }

        data = await response.json();
        statusbarFromId('statusbarCacheLoaded');
        return true;
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
        return false;
    }
}


// ----------------------------------------------------------
// Save the user's session data after a delay following a 
// modification. The delay is implemented to prevent too 
// many calls being made to the service.
// ----------------------------------------------------------
let signalSessionCachingId = null;
async function signalSessionCaching() {

    if (signalSessionCachingId != null)
        return; // Already enabled

    signalSessionCachingId = setInterval(setCache, 60000);
}


// ----------------------------------------------------------
// Saves the session user-data to the remote service
// ----------------------------------------------------------
async function setCache() {

    try {
        clearInterval(signalSessionCachingId);
        signalSessionCachingId = null;

        if (data == null) return;

        // Saving the exam to the cache
        statusbarFromId('statusbarSavingCache');

        let body = exportData(data.questions, false);
        var response = await fetch('/exameditor/cache', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            },
            body: JSON.stringify(body)
        });

        if (response.status == '401') {
            checkAccessToken();
        } else if (!response.ok && translationse.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            return;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            return;
        }

        g_elements.sessionAlert.style.backgroundColor = 'darkgreen';
        statusbarFromId('statusbarCacheSaved');
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Exports the exam as a JSON local file
// ----------------------------------------------------------
function exportjson(data) {

    const jsonData = JSON.stringify(data, null, 4);
    const blob = new Blob([jsonData], { type: 'application/json' });
    let dataUrl = URL.createObjectURL(blob);
    window.open(dataUrl, '_blank');
}


// ----------------------------------------------------------
// Clones the exam-data to get a compliance-schema for the 
// remote api.
// ----------------------------------------------------------
function exportData(questions, ignoreFlags) {

    const exportable = {
        title: data.title,
        date: data.date,
        eid: data.eid,
        bid: data.bid,
        questions: [],
        countdownOption: data.countdownOption,
        countdownMinutes: data.countdownMinutes,
        scores: data.scores,
        userId: data.userId,
        version: data.version,
        language: data.language
    };

    questions.forEach((questionData, questionIndex) => {
        exportable.questions.push(exportQuestion(questionData, questionIndex + 1, ignoreFlags));
    })

    return exportable;
}


// ----------------------------------------------------------
// Clones the question-data to get a compliance-schema  for 
// the remote api.
// ----------------------------------------------------------
function exportQuestion(questionData, questionIndex, ignoreFlags) {

    const schema = schemas.questions.find(obj => obj["kind"] === questionData.questionKind);

    var exportable = {};

    // Control values
    if (!ignoreFlags) {

        if (questionData.hasOwnProperty('muted')) exportable.muted = questionData.muted;
        if (questionData.hasOwnProperty('flagged')) exportable.flagged = questionData.flagged;
        if (questionData.hasOwnProperty('toReview')) exportable.toReview = questionData.toReview;
    }

    // Data values
    exportable.questionKind = questionData.questionKind;
    exportable.index = questionIndex;
    exportable.eTag = questionData.eTag;
    exportable.sectionIndex = questionData.sectionIndex;
    exportable.sectionName = questionData.sectionName;
    exportable.chapterIndex = questionData.chapterIndex;
    exportable.chapterName = questionData.chapterName;

    if (schema.questionText != null) exportable.questionText = questionData.questionText;
    if (schema.explanation != null) exportable.explanation = questionData.explanation;
    if (schema.correction != null) exportable.correction = questionData.correction;
    if (schema.affirmation != null) exportable.affirmation = questionData.affirmation;
    if (schema.phrase != null) exportable.phrase = questionData.phrase;
    if (schema.references != null) {
        exportable.references = questionData.references;
        exportable.referencesETag = questionData.referencesETag;
    }

    if (schema.answers != null && questionData.hasOwnProperty('answers')) {

        exportable.answers = [];


        let index = 0;

        questionData.answers.forEach(answer => {

            var exportAnswer = {};
            index++;

            if (schema.answers.answerText != null) exportAnswer.answerText = answer.answerText;
            if (schema.answers.reference) exportAnswer.reference = answer.reference;
            if (schema.answers.phrase) exportAnswer.phrase = answer.phrase;
            if (schema.answers.references) exportAnswer.references = answer.references;
            if (schema.answers.isValid) exportAnswer.isValid = answer.isValid;
            exportAnswer.index = index;
            exportAnswer.eTag = answer.eTag;

            exportable.answers.push(exportAnswer);
        });
    }

    return exportable;
}
