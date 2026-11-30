// ----------------------------------------------------------
// Loads a book structure from the service api
// ----------------------------------------------------------
async function loadBook(bid, expectedVersion) {

    try {
        hideLoadBookModal();
        statusbarFromId('statusbarLoadingBook');
        stopTransactionTask();
        var response = await fetch(`/bookeditor/book/${bid}`, {
            method: 'GET',
            cache: expectedVersion == null ? 'default' : 'no-store',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.ok) {

            const loadedBook = await response.json();

            if (expectedVersion != null && loadedBook.version !== expectedVersion)
                throw new Error(`Expected book version ${expectedVersion}, received ${loadedBook.version}.`);

            book = loadedBook;

            book.sections.forEach(section => {
                section.modified = false;

                if (section.quiz)
                    section.quiz.modified = false;

                section.chapters.forEach(chapter => chapter.modified = false);
            });

            book.reviewingTransactionId = null; // default

            currentSectionIndex = null;
            currentChapterIndex = null;

            await setCache();
        } else if (response.status == '401') {
            checkAccessToken();
            return false;
        } else if (translationsbe.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            return false;
        } else {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            return false;
        }

        currentSectionIndex = null;
        currentChapterIndex = null;

        g_elements.modificationStateLocked = true;
        await loadView(bookSectionIndex_Cover, bookSectionIndex_Chapter, -1, false);
        g_elements.modificationStateLocked = false;

        markEditorSaved();
        updateToolBarStates();

        statusbarFromId('statusbarLoadedBook');
        return true;
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
        return false;
    }
}

// ----------------------------------------------------------
// Remove the image from the cache
// ----------------------------------------------------------
async function deleteCachedImage(imageId) {

    try {
        let id = encodeURIComponent(imageId);

        var response = await fetch(`/bookeditor/cache/image/${id}`, {
            method: 'DELETE',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.ok) {
            return;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationsbe.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
        } else {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
        }
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Submits a text-spelling-check request.
// ----------------------------------------------------------
async function submitSpellingCheck(text) {

    try {

        // Sending the request
        statusbarFromId('statusbarSendingSpellingCheck');
        var response = await fetch('bookeditor/review/spelling', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            },
            body: JSON.stringify({ text: text })
        });


        if (response.ok) {

            const result = await response.json();
            book.taskTransactionId = result.transactionId;

            startTransactionTask(getSpellingCheckState, 'btn-text-review', SPELLING_CHECK_TASK_TYPE);
            statusbarFromId('statusbarSpellingCheckSent');

        } else if (response.status == '400') {

            console.warn(await response.json());
            statusbarFromId('requestValidationError', 'error');
            return;

        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationbe.hasOwnProperty(`httpError${response.status}`)) {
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
// Gets the transaction state of the spelling-check request
// ----------------------------------------------------------
async function getSpellingCheckState() {

    // Just in case the task has been canceled (remember, this method is called by an interval task).
    if (book.taskTransactionId == null)
        return;

    try {
        pauseTransactionTask();
        console.log(translationsbe['getSpellingCheckState'][lang]);
        var response = await fetch(`bookeditor/review/spelling/state?t=${book.taskTransactionId}`, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.status == '404') {
            statusbarFromId('transactionNotFound');
            stopTransactionTask();
            return;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (!response.ok && translationsbe.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            stopTransactionTask();
            return;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            stopTransactionTask();
            return;
        }

        var transaction = await response.json();

        if (transaction.state == 'Error') {
            stopTransactionTask();
        }

        if (transaction.state == 'Completed') {

            console.log('Spelling check transaction completed');
            statusbarFromId('getSpellingCheckStateCompleted');

            const text = easyMDE.codemirror.getValue();
            highlightErrors(easyMDE.codemirror, text, transaction.matches);

            stopTransactionTask();

        } else if (transaction.state == 'Error') {
            statusbarFromId('getSpellingCheckStateFailed', 'error');
        } else {
            resumeTransactionTask();
        }
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Submits a content-tuner request.
// ----------------------------------------------------------
async function submitContentTuner(audience, tone, language, content, writingType, culture) {

    try {

        const body = {
            settings: {
                audience: audience,
                language: language,
                tone: tone,
                writingType: writingType,
                culture: culture
            },
            content: content
        };

        // Sending the request
        statusbarFromId('statusbarSendingContentTuner');
        var response = await fetch('bookeditor/semantic/contenttuner', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            },
            body: JSON.stringify(body)
        });


        if (response.ok) {

            const result = await response.json();
            book.taskTransactionId = result.transactionId;

            startTransactionTask(getContentTunerState, 'btn-content-tuner', CONTENT_TUNER_TASK_TYPE);
            statusbarFromId('statusbarContentTunerSent');

        } else if (response.status == '400') {

            console.warn(await response.json());
            statusbarFromId('requestValidationError', 'error');
            return;

        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationbe.hasOwnProperty(`httpError${response.status}`)) {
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
// Gets the transaction state of the content-tuner request
// ----------------------------------------------------------
async function getContentTunerState() {

    // Just in case the task has been canceled (remember, this method is called by an interval task).
    if (book.taskTransactionId == null)
        return;

    try {
        pauseTransactionTask();
        console.log(translationsbe['getContentTunerState'][lang]);
        var response = await fetch(`bookeditor/semantic/contenttuner/state?t=${book.taskTransactionId}`, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.status == '404') {
            statusbarFromId('transactionNotFound');
            stopTransactionTask();
            return;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (!response.ok && translationsbe.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            stopTransactionTask();
            return;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            stopTransactionTask();
            return;
        }

        var transaction = await response.json();

        if (transaction.state == 'Error') {
            stopTransactionTask();
        }

        if (transaction.state == 'Completed') {

            console.log('Content tuner transaction completed');
            statusbarFromId('getContentTunerStateCompleted');

            easyMDE.value(transaction.tunedContent);
            stopTransactionTask();

        } else if (transaction.state == 'Error') {
            statusbarFromId('getContentTunerStateFailed', 'error');
        } else {
            resumeTransactionTask();
        }
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Submits a content-kpi analysis request.
// ----------------------------------------------------------
async function submitContentKpi(audience, tone, language, content, writingType, culture) {

    try {

        const body = {
            settings: {
                audience: audience,
                language: language,
                tone: tone,
                writingType: writingType,
                culture: culture
            },
            content: content,
            catalogs: getActiveCatalogs()
        };

        // Sending the request
        statusbarFromId('statusbarSendingContentKpi');
        var response = await fetch('kpi/content', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            },
            body: JSON.stringify(body)
        });


        if (response.ok) {

            const result = await response.json();
            book.taskTransactionId = result.transactionId;

            startTransactionTask(getContentKpiState, 'btn-content-kpi', CONTENT_KPI_TASK_TYPE,
                translationsbe['contentKpiTaskLabel'][lang]);
            statusbarFromId('statusbarContentKpiSent');

        } else if (response.status == '400') {

            console.warn(await response.json());
            statusbarFromId('requestValidationError', 'error');
            return;

        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationbe.hasOwnProperty(`httpError${response.status}`)) {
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
// Gets the transaction state of the content-kpi request
// ----------------------------------------------------------
async function getContentKpiState() {

    // Just in case the task has been canceled (remember, this method is called by an interval task).
    if (book.taskTransactionId == null)
        return;

    try {
        pauseTransactionTask();
        console.log(translationsbe['getContentKpiState'][lang]);
        var response = await fetch(`kpi/content/state?t=${book.taskTransactionId}`, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.status == '404') {
            statusbarFromId('transactionNotFound');
            stopTransactionTask();
            return;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (!response.ok && translationsbe.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            stopTransactionTask();
            return;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            stopTransactionTask();
            return;
        }

        var transaction = await response.json();

        if (transaction.state == 'Error') {
            stopTransactionTask();
        }

        if (transaction.state == 'Completed') {

            console.log('Content KPI transaction completed');
            statusbarFromId('getContentKpiStateCompleted');

            stopTransactionTask();
            renderContentKpiMeasures(transaction);

        } else if (transaction.state == 'Error') {
            statusbarFromId('getContentKpiStateFailed', 'error');
        } else {
            resumeTransactionTask();
        }
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Submits a Collaborative-AI-Writer request.
// ----------------------------------------------------------
async function submitTextWriter(scope, title, tags, content, references, sectionIndex, chapterIndex) {

    try {
        const body = {
            book: book,
            settings: {
                scope: scope,
                writeTitle: title,
                writeContent: content,
                writeTags: tags,
                writeExternalReferences: references,
                sectionIndex: sectionIndex,
                chapterIndex: chapterIndex
            }
        };

        // Sending the request
        statusbarFromId('statusbarSendingTextWriter');
        var response = await fetch('bookeditor/semantic/writer', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            },
            body: JSON.stringify(body)
        });


        if (response.ok) {

            const result = await response.json();
            book.taskTransactionId = result.transactionId;

            startTransactionTask(getTextWriterState, 'btn-ai-writer', TEXT_WRITER_TASK_TYPE);
            statusbarFromId('statusbarTextWriterSent');

        } else if (response.status == '400') {

            console.warn(await response.json());
            statusbarFromId('requestValidationError', 'error');
            return;

        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationbe.hasOwnProperty(`httpError${response.status}`)) {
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
// Gets the transaction state of the Collaborative-AI-Writer request
// ----------------------------------------------------------
async function getTextWriterState() {

    // Just in case the task has been canceled (remember, this method is called by an interval task).
    if (book.taskTransactionId == null)
        return;

    try {
        pauseTransactionTask();
        console.log(translationsbe['getTextWriterState'][lang]);
        var response = await fetch(`bookeditor/semantic/writer/state?t=${book.taskTransactionId}`, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.status == '404') {
            statusbarFromId('transactionNotFound');
            stopTransactionTask();
            return;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (!response.ok && translationsbe.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            stopTransactionTask();
            return;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            stopTransactionTask();
            return;
        }

        var transaction = await response.json();

        if (transaction.state == 'Error') {
            stopTransactionTask();
        }

        if (transaction.state == 'Completed') {

            console.log('Collaborative-AI-Writer transaction completed');
            statusbarFromId('getTextWriterStateCompleted');

            stopTransactionTask();
            updateWrittenText(transaction);

        } else if (transaction.state == 'Error') {
            statusbarFromId('getTextWriterStateFailed', 'error');
        } else {
            resumeTransactionTask();
        }
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Submits a content-kpi examples analysis request.
// ----------------------------------------------------------
async function submitContentKpiExamples(content, measure, buttonId, examplesContainer) {

    try {
        const body = {
            content: content,
            measure: measure
        };

        // Sending the request
        statusbarFromId('statusbarSendingContentKpiExamples');
        var response = await fetch('kpi/content/examples', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            },
            body: JSON.stringify(body)
        });


        if (response.ok) {

            const result = await response.json();
            book.taskTransactionId = result.transactionId;

            startTransactionTask(() => getContentKpiExamplesState(examplesContainer, measure),
                buttonId, CONTENT_KPI_EXAMPLES_TASK_TYPE,
                getKpiName(measure.categoryId, measure.categoryName));

            statusbarFromId('statusbarContentKpiExamplesSent');

        } else if (response.status == '400') {

            console.warn(await response.json());
            statusbarFromId('requestValidationError', 'error');
            return;

        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationbe.hasOwnProperty(`httpError${response.status}`)) {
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
// Gets the transaction state of the content-kpi examples request
// ----------------------------------------------------------
async function getContentKpiExamplesState(examplesContainer, measure) {

    // Just in case the task has been canceled (remember, this method is called by an interval task).
    if (book.taskTransactionId == null)
        return;

    try {
        pauseTransactionTask();
        console.log(translationsbe['getContentKpiExamplesState'][lang]);
        var response = await fetch(`kpi/content/examples/state?t=${book.taskTransactionId}`, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.status == '404') {
            statusbarFromId('transactionNotFound');
            stopTransactionTask();
            return;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (!response.ok && translationsbe.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            stopTransactionTask();
            return;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            stopTransactionTask();
            return;
        }

        var transaction = await response.json();

        if (transaction.state == 'Error') {
            stopTransactionTask();
        }

        if (transaction.state == 'Completed') {

            console.log('Content KPI-Examples transaction completed');
            statusbarFromId('getContentKpiExamplesStateCompleted');

            stopTransactionTask();
            renderContentKpiMeasureExample(transaction.examples, examplesContainer, measure, false);

        } else if (transaction.state == 'Error') {
            statusbarFromId('getContentKpiExamplesStateFailed', 'error');
            stopContentKpiMeasureExample(examplesContainer, measure);
        } else {
            resumeTransactionTask();
        }
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Submits a text-expansion request.
// ----------------------------------------------------------
async function submitTextExpansion(content, level, layout, bookTitle, sectionTitle, chapterTitle) {

    try {

        const body = {
            content: content,
            level: level,
            layout: layout,
            bookTitle: bookTitle,
            sectionTitle: sectionTitle,
            chapterTitle: chapterTitle
        };

        // Sending the request
        statusbarFromId('statusbarTextExpansion');
        var response = await fetch('bookeditor/semantic/textexpansion', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            },
            body: JSON.stringify(body)
        });


        if (response.ok) {

            const result = await response.json();
            book.taskTransactionId = result.transactionId;

            startTransactionTask(getTextExpansionState, 'btn-text-expansion', TEXT_EXPANSION_TASK_TYPE);
            statusbarFromId('statusbarTextExpansionSent');

        } else if (response.status == '400') {

            console.warn(await response.json());
            statusbarFromId('requestValidationError', 'error');
            return;

        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationbe.hasOwnProperty(`httpError${response.status}`)) {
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
// Gets the transaction state of the text-expansion request
// ----------------------------------------------------------
async function getTextExpansionState() {

    // Just in case the task has been canceled (remember, this method is called by an interval task).
    if (book.taskTransactionId == null)
        return;

    try {
        pauseTransactionTask();
        console.log(translationsbe['getContentTunerState'][lang]);
        var response = await fetch(`bookeditor/semantic/textexpansion/state?t=${book.taskTransactionId}`, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.status == '404') {
            statusbarFromId('transactionNotFound');
            stopTransactionTask();
            return;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (!response.ok && translationsbe.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            stopTransactionTask();
            return;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            stopTransactionTask();
            return;
        }

        var transaction = await response.json();

        if (transaction.state == 'Error') {
            stopTransactionTask();
        }

        if (transaction.state == 'Completed') {

            console.log('Text expansion transaction completed');
            statusbarFromId('textExpansionStateCompleted');

            easyMDE.value(transaction.expandedContent);
            stopTransactionTask();

        } else if (transaction.state == 'Error') {
            statusbarFromId('textExpansionStateFailed', 'error');
        } else {
            resumeTransactionTask();
        }
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Submits a structure-text request.
// ----------------------------------------------------------
async function submitStructureText(content, layout) {

    try {

        const body = {
            content: content,
            layout: layout
        };

        // Sending the request
        statusbarFromId('statusbarStructureText');
        var response = await fetch('bookeditor/review/structuretext', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            },
            body: JSON.stringify(body)
        });


        if (response.ok) {

            const result = await response.json();
            book.taskTransactionId = result.transactionId;

            startTransactionTask(getStructureTextState, 'btn-refactor-text', STRUCTURE_TEXT_TASK_TYPE);
            statusbarFromId('statusbarStructureTextSent');

        } else if (response.status == '400') {

            console.warn(await response.json());
            statusbarFromId('requestValidationError', 'error');
            return;

        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationbe.hasOwnProperty(`httpError${response.status}`)) {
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
// Gets the transaction state of the structure-text request
// ----------------------------------------------------------
async function getStructureTextState() {

    // Just in case the task has been canceled (remember, this method is called by an interval task).
    if (book.taskTransactionId == null)
        return;

    try {
        pauseTransactionTask();
        console.log(translationsbe['getTextStructureState'][lang]);
        var response = await fetch(`bookeditor/review/structuretext/state?t=${book.taskTransactionId}`, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.status == '404') {
            statusbarFromId('transactionNotFound');
            stopTransactionTask();
            return;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (!response.ok && translationsbe.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            stopTransactionTask();
            return;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            stopTransactionTask();
            return;
        }

        var transaction = await response.json();

        if (transaction.state == 'Error') {
            stopTransactionTask();
        }

        if (transaction.state == 'Completed') {

            console.log('Structure text transaction completed');
            statusbarFromId('getTextStructureStateCompleted');

            easyMDE.value(transaction.structuredContent);
            stopTransactionTask();

        } else if (transaction.state == 'Error') {
            statusbarFromId('textExpansionStateFailed', 'error');
        } else {
            resumeTransactionTask();
        }
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Save the book to the service api
// ----------------------------------------------------------
async function saveBook() {

    if (g_elements.edited != true) {
        return;
    }

    try {
        statusbarFromId('statusbarSavingBook');
        syncActiveContent();
        var response = await fetch(`/bookeditor/book`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            },
            body: JSON.stringify(getBookDto(false))
        });

        if (response.ok) {

            book.version = book.version + 1;
            book.reviewingTransactionId = null; // default
            await setCache();
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (translationsbe.hasOwnProperty(`httpError${response.status}`)) {

            if (response.headers.get('content-type')?.includes('application/json')) {
                const errorJson = await response.json();
                console.error('Error details:', errorJson);
            }

            statusbarFromId(`httpError${response.status}`, 'error');
            return;
        } else {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            return;
        }

        markEditorSaved();
        updateToolBarStates();

        statusbarFromId('statusbarWrittenBook');
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}


// ----------------------------------------------------------
// Gets all books from the user's collection
// ----------------------------------------------------------
async function getBooks() {

    statusbarFromId('statusbarLoadingBookList');
    try {

        var response = await fetch('/bookeditor/books', {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            }
        });

        if (response.status == '404') {
            statusbarFromId('statusbarBookListNotFound');
            return false;
        } else if (response.status == '401') {
            checkAccessToken();
        } else if (!response.ok && translationsbe.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            return false;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            return false;
        }

        books = await response.json();
        statusbarFromId('statusbarBookListLoaded');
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
// Persist the book to the user-cache
// ----------------------------------------------------------
// Cache writes must be serialized.  Several editor actions can request a save
// while an earlier POST is still in flight; allowing those requests to finish
// out of order lets an older snapshot overwrite a newer image selection.
let cacheWriteChain = Promise.resolve();

function setCache() {
    const write = cacheWriteChain.then(() => saveCache());
    // Keep the chain usable after a failed request while returning the actual
    // request promise to callers that want to await completion.
    cacheWriteChain = write.catch(() => undefined);
    return write;
}

function waitForCacheWrites() {
    return cacheWriteChain;
}

async function saveCache() {

    try {
        clearInterval(signalSessionCachingId);
        signalSessionCachingId = null;

        if (book == null) return;

        syncActiveContent();

        // Saving the exam to the cache
        statusbarFromId('statusbarSavingCache');
        var response = await fetch('/bookeditor/cache', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'language': lang
            },
            body: JSON.stringify(getBookDto(true))
        });

        if (response.status == '401') {
            checkAccessToken();
        } else if (!response.ok && translationsbe.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            console.warn(response);
            return;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            return;
        }

        markBookCached();
        statusbarFromId('statusbarCacheSaved');
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
    }
}



// ----------------------------------------------------------
// Load the session user-data from the remote service
// ----------------------------------------------------------
async function getCache() {

    statusbarFromId('statusbarCacheLoading');
    try {

        var response = await fetch('/bookeditor/cache', {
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
        } else if (!response.ok && translationsbe.hasOwnProperty(`httpError${response.status}`)) {
            statusbarFromId(`httpError${response.status}`, 'error');
            return false;
        } else if (!response.ok) {
            statusbarFromId('httpErrorXXX', 'error', `http/${response.status}`);
            return false;
        }

        book = await response.json();
        statusbarFromId('statusbarCacheLoaded');
        return true;
    }
    catch (error) {

        console.warn(error);
        statusbarFromId('networkException', 'error');
        return false;
    }
}


function getBookDto(addKpi) {

    var data = {
        etag: book.etag,
        bid: book.bid,
        title: book.title,
        tags: book.tags,
        language: book.language,
        summary: book.summary,
        imageId: book.imageId,
        sections: book.sections.map(section => ({
            etag: section.etag,
            title: section.title,
            index: section.index,
            chapters: section.chapters.map(chapter => ({
                etag: chapter.etag,
                title: chapter.title,
                content: chapter.content,
                index: chapter.index,
                kpiReport: chapter.kpiReport && addKpi == true ? convertToKpiReport(chapter.kpiReport) : null,
                externalReferences: chapter.externalReferences,
                imageId: chapter.imageId
            })),
            quiz: section.quiz
        })),
        version: book.version
    };

    if (addKpi == true)
        data.kpiReport = convertToKpiReport(book.kpiReport);

    return data;
}


function convertToKpiReport(data) {

    if (data == null)
        return null;

    return {
        kpi: {
            measures: data.kpi.measures.map(measure => {
                return {
                    catalog: measure.catalog,
                    categoryId: measure.categoryId,
                    categoryName: measure.categoryName,
                    description: measure.description,
                    recommendation: measure.recommendation,
                    severity: measure.severity,
                    examples: (measure.examples ?? []).map(example => {
                        return {
                            index: example.index,
                            example: example.example,
                            recommendation: example.recommendation
                        }
                    })
                };
            })
        }
    }
}


// ----------------------------------------------------------
// Uploads an editor image through the Book Editor API.
// ----------------------------------------------------------
async function asyncUploadImage(sectionIndex, chapterIndex, imgBlob) {

    try {
        statusbarFromId('uploadingImage');

        // Let a previously queued cache POST finish before the API updates
        // the cache with this upload. Otherwise that older POST could arrive
        // after the upload and restore the previous imageId.
        await waitForCacheWrites();

        const targetQuery = sectionIndex == bookSectionIndex_Cover
            ? ''
            : `?sectionIndex=${encodeURIComponent(sectionIndex)}&chapterIndex=${encodeURIComponent(chapterIndex)}`;
        const response = await fetch(`/bookeditor/cache/image/upload${targetQuery}`, {
            method: 'POST',
            headers: {
                'Content-Type': (imgBlob && imgBlob.type) || 'image/jpeg',
            },
            body: imgBlob
        });

        if (response.ok) {
            const uploadResult = await response.json();

            if (sectionIndex == bookSectionIndex_Cover) {
                book.imageUrl = uploadResult.imageUrl;
                book.imageId = uploadResult.imageId;
            } else if (chapterIndex == bookChapterIndex_Quiz) {
                console.error('Invalid view to edit image');
            } else {
                book.sections[sectionIndex].chapters[chapterIndex].imageUrl = uploadResult.imageUrl;
                book.sections[sectionIndex].chapters[chapterIndex].imageId = uploadResult.imageId;
            }

            await setCache();
            isUploadingImage = false;
            statusbarFromId('imageImported');
        } else {
            isUploadingImage = false;
            let errText = '';
            let maxImageSizeMb = null;
            if (response.status == 413) {
                const errorPayload = await response.json().catch(() => null);
                maxImageSizeMb = errorPayload?.maxImageSizeMb;
            } else {
                errText = await response.text().catch(() => '');
            }
            console.error(`Upload failed: ${response.status} ${response.statusText}${errText ? ' - ' + errText : ''}`);

            await removeImage();
            if (response.status == 415 || response.status == 400) {
                statusbarFromId('unsupportedImageFormat', 'error');
            } else if (response.status == 413) {
                const maxSizeText = maxImageSizeMb == null ? '?' : maxImageSizeMb;
                statusbarFromId('httpError413', 'error', null,
                    [{ key: '{max}', value: maxSizeText }]);
            } else {
                statusbarFromId('uploadingImageFailed', 'error');
            }
        }
    } catch (err) {
        isUploadingImage = false;

        console.error('Image upload failed:', err);
        await removeImage();
        statusbarFromId('uploadingImageFailed', 'error');
    }
}
