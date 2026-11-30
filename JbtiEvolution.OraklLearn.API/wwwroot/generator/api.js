// --------------------------------------------------------
// Get the collection of books accessible by the user
// --------------------------------------------------------
async function getBookCollection(failurePromise) {

    const request = async function request(headers) {

        return await fetch('/collection/books', {
            method: 'GET',
            headers: headers
        });
    }

    const ok = async function ok(response) {

        collection = await response.json();
    }

    return await httpInvoke(request, ok, failurePromise);
}


// --------------------------------------------------------
// Gets the book structure for an existing book.
// --------------------------------------------------------
async function getBookStructure(bid, okPromise, failurePromise) {

    const request = async function request(headers) {

        return await fetch(`/bookstructure/${bid}`, {
            method: 'GET',
            headers: headers
        });
    }

    return await httpInvoke(request, okPromise, failurePromise);
}


// --------------------------------------------------------
// Submit a book subject optimization transaction.
// --------------------------------------------------------
async function transactionFinetunePrompt() {

    const request = async function request(headers) {

        const requestData = {
            settings: {
                language: getLocalStorageItem(dataBookPrefix1 + 'selLanguage', ''),
                subject: getLocalStorageItem(dataPrefixTopic + 'txtSubject', ''),
                keywords: getLocalStorageItem(dataPrefixTopic + 'txtKeywords', '')
            },
            presentedCost: invoicePresentedCost
        };

        return await fetch('/finetuneprompt', {
            method: 'POST',
            headers: headers,
            body: JSON.stringify(requestData)
        });
    }

    const ok = async function ok(response) {

        let data = await response.json();
        transactionId = data.transactionId;
        startTransactionMonitor(transactionId, 'FINETUNE-PROMPT');
    }

    const failure = function failure(code) {
        appendConsoleText(translationsbd['optimizeBookTopicFailed'][lang]);
    }

    return await httpInvoke(request, ok, failure);
}


// --------------------------------------------------------
// Submit a book structure generation transaction.
// --------------------------------------------------------
async function transactionBookStructure() {

    function getValue(value) {
        if (value == 'INVALID_VALUE') throw new Error('INVALID_VALUE for ' + value);
        return value;
    }

    const request = async function request(headers) {

        const requestData = {
            settings: {
                subject: getValue(getLocalStorageItem(dataPrefixTopic + 'txtSubject', 'INVALID_VALUE')),
                keywords: getValue(getLocalStorageItem(dataPrefixTopic + 'txtKeywords', 'INVALID_VALUE')),
                language: getValue(getLocalStorageItem(dataBookPrefix1 + 'selLanguage', 'INVALID_VALUE')),
                bookImageEnabled: getValue(getLocalStorageItem(dataBookPrefix1 + 'chkBookImage', false)) == 'true',
                chapterImageEnabled: getValue(getLocalStorageItem(dataBookPrefix1 + 'chkChapterImages', false)) == 'true',
                audioEnabled: getValue(getLocalStorageItem(dataBookPrefix2 + 'chkAudioBook', false)) == 'true',
                chapterCount: getValue(getLocalStorageItem(dataBookPrefix1 + 'numChapterCount', 'INVALID_VALUE')),
                verbosity: getValue(getLocalStorageItem(dataBookPrefix1 + 'selVerbosity', 'INVALID_VALUE')),
                voice: getValue(getLocalStorageItem(dataBookPrefix2 + 'selVoice', 'INVALID_VALUE')),
                quizEnabled: getValue(getLocalStorageItem(dataBookPrefix1 + 'chkQuiz', true)) == 'true',
                sourceEnabled: getValue(getLocalStorageItem(dataBookPrefix1 + 'chkSource', true)) == 'true',
                presentedInvoice: {
                    cost: invoicePresentedCost
                },
                perspective: getValue(getLocalStorageItem(dataBookPrefix1 + 'selPerspective', 'INVALID_VALUE')),
                skill: getValue(getLocalStorageItem(dataBookPrefix1 + 'selSkill', 'INVALID_VALUE')),
                constraints: {
                    location: getValue(getLocalStorageItem(dataBookPrefix2 + 'txtFilterLocation', 'INVALID_VALUE')),
                    period: getValue(getLocalStorageItem(dataBookPrefix2 + 'txtFilterPeriod', 'INVALID_VALUE')),
                    job: getValue(getLocalStorageItem(dataBookPrefix2 + 'txtFilterJob', 'INVALID_VALUE')),
                    audience: getValue(getLocalStorageItem(dataBookPrefix2 + 'selFilterAudience', 'INVALID_VALUE'))
                }
            }
        };

        return await fetch('/bookstructure', {
            method: 'POST',
            headers: headers,
            body: JSON.stringify(requestData)
        });
    }

    const ok = async function ok(response) {

        let data = await response.json();
        transactionId = data.transactionId;

        startTransactionMonitor(transactionId, 'BOOK-STRUCTURE');
    }

    const failure = function failure(code) {

        appendConsoleText(translationsbd['generateBookStructureFailed'][lang]);
    }

    return await httpInvoke(request, ok, failure);
}


// --------------------------------------------------------
// Submit a book structure generation transaction from an 
// existing book as a reference.
// --------------------------------------------------------
async function transactionDeeperBookStructure() {

    function getValue(value) {
        if (value == 'INVALID_VALUE') throw new Error('INVALID_VALUE for ' + value);
        return value;
    }

    const request = async function request(headers) {

        const requestData = {
            settings: {
                language: getValue(getLocalStorageItem(dataBookPrefix1 + 'selLanguage', 'INVALID_VALUE')),
                bookImageEnabled: getValue(getLocalStorageItem(dataBookPrefix1 + 'chkBookImage', false)) == 'true',
                chapterImageEnabled: getValue(getLocalStorageItem(dataBookPrefix1 + 'chkChapterImages', false)) == 'true',
                audioEnabled: getValue(getLocalStorageItem(dataBookPrefix2 + 'chkAudioBook', false)) == 'true',
                chapterCount: getValue(getLocalStorageItem(dataBookPrefix1 + 'numChapterCount', 'INVALID_VALUE')),
                verbosity: getValue(getLocalStorageItem(dataBookPrefix1 + 'selVerbosity', 'INVALID_VALUE')),
                voice: getValue(getLocalStorageItem(dataBookPrefix2 + 'selVoice', 'INVALID_VALUE')),
                quizEnabled: getValue(getLocalStorageItem(dataBookPrefix1 + 'chkQuiz', true)) == 'true',
                sourceEnabled : getValue(getLocalStorageItem(dataBookPrefix1 + 'chkSource', true)) == 'true',
                perspective: getValue(getLocalStorageItem(dataBookPrefix1 + 'selPerspective', 'INVALID_VALUE')),
                skill: getValue(getLocalStorageItem(dataBookPrefix1 + 'selSkill', 'INVALID_VALUE')),
                constraints: {
                    location: getValue(getLocalStorageItem(dataBookPrefix2 + 'txtFilterLocation', 'INVALID_VALUE')),
                    period: getValue(getLocalStorageItem(dataBookPrefix2 + 'txtFilterPeriod', 'INVALID_VALUE')),
                    job: getValue(getLocalStorageItem(dataBookPrefix2 + 'txtFilterJob', 'INVALID_VALUE')),
                    audience: getValue(getLocalStorageItem(dataBookPrefix2 + 'selFilterAudience', 'INVALID_VALUE'))
                },
                bid: getValue(getLocalStorageItem(dataBookRefPrefix + 'txtBid', 'INVALID_VALUE')),
                fragment: getValue(getLocalStorageItem(dataBookRefPrefix + 'selDeepFragment', 'INVALID_VALUE'))
            },
            presentedCost: invoicePresentedCost
        };

        return await fetch('/bookdeeper', {
            method: 'POST',
            headers: headers,
            body: JSON.stringify(requestData)
        });
    }

    const ok = async function ok(response) {

        let data = await response.json();
        transactionId = data.transactionId;

        startTransactionMonitor(transactionId, 'BOOK-DEEPER-STRUCTURE');
    }

    const failure = function failure(response) {

        appendConsoleText(translationsbd['generateDeeperBookStructureFailed'][lang]);
    }

    return await httpInvoke(request, ok, failure);
}


// --------------------------------------------------------
// Submit a book regeneration transaction.
// --------------------------------------------------------
async function regenerateBook() {

    function getValue(value) {
        if (value == 'INVALID_VALUE') throw new Error('INVALID_VALUE for ' + value);
        return value;
    }

    let book = localStorage.getItem(dataTransitPrefix + 'bookDefinition');
    var editedBook;


    if (book) {
        editedBook = JSON.parse(book);
        console.log('Edited book loaded from cache');
        console.log(editedBook);
    } else {
        let error = translationsbd['missingCachedBook'][lang];
        console.warn(error);
        alert(error);
        return;
    }


    const userBid = existingBookStructure.bid;
    if (editedBook.bid != userBid) {
        let error = `The BID provided by the user (${editedBook.bid}) does not match the book stored in the cache (${userBid}).`;
        console.error(error);
        alert(error);
        return;
    }


    const request = async function request(headers) {

        var requestData = {
            settings: {
                bookImageEnabled: getValue(getLocalStorageItem(dataBookRegenPrefix + 'chkBookImage', false)) == 'true',
                chapterImageEnabled: getValue(getLocalStorageItem(dataBookRegenPrefix + 'chkChapterImages', false)) == 'true',
                audioEnabled: getValue(getLocalStorageItem(dataBookRegenPrefix + 'chkAudioBook', false)) == 'true',
                voice: getValue(getLocalStorageItem(dataBookRegenPrefix + 'selVoice', 'INVALID_VALUE')),
                quizEnabled: false,
                sourceEnabled: false,
                presentedInvoice: {
                    items: invoicePresentedItems,
                    cost: invoicePresentedCost
                }
            },
            book: editedBook
        }

        return await fetch('/bookregenerator', {
            method: 'POST',
            headers: headers,
            body: JSON.stringify(requestData)
        });
    }

    const ok = async function ok(response) {

        let data = await response.json();
        transactionId = data.transactionId;

        startTransactionMonitor(transactionId, 'BOOK-REGENERATION');
    }

    const failure = async function failure(response) {
        let errorMessage = `HTTP ${response.status}`;

        try {
            const error = await response.json();
            errorMessage = typeof error === 'string'
                ? error
                : error.message ?? error.detail ?? error.title ?? errorMessage;
        }
        catch (error) {
            console.warn('Unable to read the book regeneration error response.', error);
        }

        alert(errorMessage);
        appendConsoleText(translationsbd['regenerateBookFailed'][lang]);
    }

    return await httpInvoke(request, ok, failure);
}


// --------------------------------------------------------
// Submit a book content generation transaction.
// --------------------------------------------------------
async function transactionGenBook(transactionType) {

    function getValue(value) {
        if (value == 'INVALID_VALUE') throw new Error('INVALID_VALUE for ' + value);
        return value;
    }

    const request = async function request(headers) {

        const clonedStructure = JSON.parse(JSON.stringify(bookStructure.sections));

        // We remove the introduction and conclusion as they will be generated by the server.
        clonedStructure.shift();
        clonedStructure.pop();

        var requestData = {
            subject: getValue(getLocalStorageItem(dataPrefixTopic + 'txtSubject', 'INVALID_VALUE')),
            keywords: getValue(getLocalStorageItem(dataPrefixTopic + 'txtKeywords', 'INVALID_VALUE')),
            language: getValue(getLocalStorageItem(dataBookPrefix1 + 'selLanguage', 'INVALID_VALUE')),
            bookImageEnabled: getValue(getLocalStorageItem(dataBookPrefix1 + 'chkBookImage', false)) == 'true',
            chapterImageEnabled: getValue(getLocalStorageItem(dataBookPrefix1 + 'chkChapterImages', false)) == 'true',
            audioEnabled: getValue(getLocalStorageItem(dataBookPrefix2 + 'chkAudioBook', false)) == 'true',
            chapterCount: getValue(getLocalStorageItem(dataBookPrefix1 + 'numChapterCount', 'INVALID_VALUE')),
            verbosity: getValue(getLocalStorageItem(dataBookPrefix1 + 'selVerbosity', 'INVALID_VALUE')),
            voice: getValue(getLocalStorageItem(dataBookPrefix2 + 'selVoice', 'INVALID_VALUE')),
            sections: clonedStructure,
            presentedInvoice: {
                items: invoicePresentedItems,
                cost: invoicePresentedCost
            },
            quizEnabled: getValue(getLocalStorageItem(dataBookPrefix1 + 'chkQuiz', true)) == 'true',
            sourceEnabled: getValue(getLocalStorageItem(dataBookPrefix1 + 'chkSource', true)) == 'true',
            perspective: getValue(getLocalStorageItem(dataBookPrefix1 + 'selPerspective', 'INVALID_VALUE')),
            skill: getValue(getLocalStorageItem(dataBookPrefix1 + 'selSkill', 'INVALID_VALUE')),
            constraints: {
                location: getValue(getLocalStorageItem(dataBookPrefix2 + 'txtFilterLocation', 'INVALID_VALUE')),
                period: getValue(getLocalStorageItem(dataBookPrefix2 + 'txtFilterPeriod', 'INVALID_VALUE')),
                job: getValue(getLocalStorageItem(dataBookPrefix2 + 'txtFilterJob', 'INVALID_VALUE')),
                audience: getValue(getLocalStorageItem(dataBookPrefix2 + 'selFilterAudience', 'INVALID_VALUE'))
            }
        }

        return await fetch('/bookgenerator', {
            method: 'POST',
            headers: headers,
            body: JSON.stringify(requestData)
        });
    }

    const ok = async function ok(response) {

        let data = await response.json();
        transactionId = data.transactionId;

        startTransactionMonitor(transactionId, transactionType);
    }

    const failure = function failure(response) {

        appendConsoleText(translationsbd['generateBookFailed'][lang]);
    }

    return await httpInvoke(request, ok, failure);
}


// --------------------------------------------------------
// Submit an exam generation transaction.
// --------------------------------------------------------
async function transactionGenExam() {

    function getValue(value) {
        if (value == 'INVALID_VALUE') throw new Error('INVALID_VALUE for ' + value);
        return value;
    }

    function getWeighting(checkboxId, selectId) {

        let isChecked = getValue(getLocalStorageItem(dataExamQuestionPrefix + checkboxId, false)) == 'true';

        if (isChecked == true)
            return getValue(getLocalStorageItem(dataExamQuestionPrefix + selectId, 'INVALID_VALUE'));
        else
            return null;
    }

    const request = async function request(headers) {

        const requestData = {
            language: getValue(getLocalStorageItem(dataExamSettingsPrefix + 'selExamLanguage', 'INVALID_VALUE')),
            bid: getValue(getLocalStorageItem(dataBookRefPrefix + 'txtBid', 'INVALID_VALUE')),
            questions: getValue(getLocalStorageItem(dataExamSettingsPrefix + 'selExamQuestionCount', 'INVALID_VALUE')),
            choicesWeighting: getWeighting('chkQuestionChoices', 'selQuestionChoices'),
            selectWeighting: getWeighting('chkQuestionSelect', 'selQuestionSelect'),
            yesNoWeighting: getWeighting('chkQuestionYesNo', 'selQuestionYesNo'),
            textWeighting: getWeighting('chkQuestionText', 'selQuestionText'),
            wordBoxWeighting: getWeighting('chkQuestionWordbox', 'selQuestionWordbox'),
            findErrorWeighting: getWeighting('chkQuestionFindError', 'selQuestionFindError'),
            lineLinkWeighting: getWeighting('chkQuestionLineLink', 'selQuestionLineLink'),
            intruderWeighting: getWeighting('chkQuestionIntruder', 'selQuestionIntruder'),
            matrixCategoryWeighting: getWeighting('chkQuestionMatrixCategory', 'selQuestionMatrixCategory'),
            flowWeighting: getWeighting('chkQuestionFlow', 'selQuestionFlow'),
            scrambledWeighting: getWeighting('chkQuestionScrambled', 'selQuestionScrambled'),
            presentedChapterCount: invoicePresentedChapterCount,
            presentedCost: invoicePresentedCost,
            countdown: getValue(getLocalStorageItem(dataExamSettingsPrefix + 'selExamCountdown', 'INVALID_VALUE')),
            countdownOption: getValue(getLocalStorageItem(dataExamSettingsPrefix + 'selExamCountdownOption', 'INVALID_VALUE'))
        };

        return await fetch('/examgenerator', {
            method: 'POST',
            headers: headers,
            body: JSON.stringify(requestData)
        });
    }

    const ok = async function ok(response) {

        let data = await response.json();
        transactionId = data.transactionId;

        startTransactionMonitor(transactionId, 'BOOK-EXAM');
    }

    const failure = function failure(response) {

        appendConsoleText(translationsbd['generateExamFailed'][lang]);
    }

    return await httpInvoke(request, ok, failure);
}


// --------------------------------------------------------
// Get the processing state on the server side of a transaction.
// --------------------------------------------------------
async function readTransactionState(okPromise, failurePromise) {

    var transactionId = localStorage.getItem('active_transaction_id');
    var transactionType = localStorage.getItem('active_transaction_type');

    if (transactionId == null || transactionId == '')
        return;

    var url = null;
    if (transactionType == 'BOOK-GENERATOR' || transactionType == 'BOOK-DEEPER-GENERATOR')
        url = '/bookgenerator/state';
    else if (transactionType == 'BOOK-REGENERATION')
        url = '/bookregenerator/state';
    else if (transactionType == 'BOOK-DEEPER-STRUCTURE')
        url = '/bookdeeper/state';
    else if (transactionType == 'BOOK-STRUCTURE')
        url = '/bookstructure/state';
    else if (transactionType == 'FINETUNE-PROMPT')
        url = '/finetuneprompt/state';
    else if (transactionType == 'BOOK-EXAM')
        url = '/examgenerator/state';
    else
        return;


    if (consoleRefreshIntervalId != -1) {
        clearInterval(consoleRefreshIntervalId);
        consoleRefreshIntervalId = -1;
    }

    const request = async function request(headers) {

        return await fetch(`${url}?t=${transactionId}`, {
            method: 'GET',
            headers: headers
        });
    }

    const ok = async function ok(response) {

        let jsonResponse = await response.json();

        console.log('Transaction state ' + jsonResponse.state);

        if (jsonResponse.state != 'Pending' && jsonResponse.state != 'Running') {

            localStorage.removeItem('active_transaction_id');
            localStorage.removeItem('active_transaction_type');
        }

        if (jsonResponse.state == 'Completed')
            okPromise(jsonResponse, transactionType);
        else if (jsonResponse.state == 'Error')
            failurePromise(jsonResponse, transactionType);
        else {

            if (jsonResponse.state == 'Pending' || jsonResponse.state == 'Running')
                okPromise(jsonResponse, transactionType);

            consoleRefreshIntervalId = setInterval(() => {
                readTransactionState(okPromise, failurePromise);
            }, 5000);
        }
    }

    await httpInvoke(request, ok, failurePromise);
}
