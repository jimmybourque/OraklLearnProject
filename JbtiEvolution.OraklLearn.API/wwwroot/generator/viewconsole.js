var consoleRefreshIntervalId = -1;
var transactionStartedAt = null;
var transactionAgeIntervalId = -1;
var transactionLastUpdate = null;
var consoleOnceWarningMessage = null;


// --------------------------------------------------------
// Display the console showing the progress of a task 
// running on the server.  
// --------------------------------------------------------
function renderConsole(params) {

    container = createUserInputsView('viewConsole');
    container.id = 'renderConsole';
    container.classList.add('user-input');

    const header = document.createElement('div');
    header.classList.add('view-description');
    header.innerText = translationsbd[`${params}ConsoleHeader`][lang];
    container.appendChild(header);


    if (consoleOnceWarningMessage != null) {

        const oneWarning = document.createElement('div');
        oneWarning.classList.add('view-description');
        oneWarning.style.color = '#004085';
        oneWarning.style.fontSize = '12px';
        oneWarning.style.fontWeight = 'bold';
        oneWarning.innerText = consoleOnceWarningMessage;
        container.appendChild(oneWarning);

        consoleOnceWarningMessage = null; // Wipe the one-time user message
    }

    const consoleContainer = document.createElement('div');
    consoleContainer.classList.add('user-input');

    const output = document.createElement('textarea');
    output.classList.add('console-output');
    output.id = 'consoleOutput';
    output.innerText = '> ' + translationsbd['transactionQueued'][lang];
    container.appendChild(output);

    const timer = document.createElement('div');
    timer.id = 'consoleTimer';
    timer.classList.add('console-timer');
    container.appendChild(timer);

    const serverUpdate = document.createElement('div');
    serverUpdate.id = 'consoleServerUpdate';
    serverUpdate.classList.add('console-timer');
    container.appendChild(serverUpdate);

    const downloadButton = document.createElement('button');
    downloadButton.id = 'downloadConsoleTrace';
    downloadButton.classList.add('console-download-button');
    downloadButton.type = 'button';
    downloadButton.innerText = translationsbd['downloadConsoleTrace'][lang];
    downloadButton.addEventListener('click', downloadConsoleTrace);
    container.appendChild(downloadButton);

    return container;
}

// --------------------------------------------------------
// Download the current console content as a text file.
// --------------------------------------------------------
function downloadConsoleTrace() {

    const output = document.getElementById('consoleOutput');

    if (output == null)
        return;

    const text = output.value || output.textContent || output.innerText || '';
    const blob = new Blob([text], { type: 'text/plain;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement('a');
    anchor.href = url;
    anchor.download = 'trace_console.txt';
    document.body.appendChild(anchor);
    anchor.click();
    document.body.removeChild(anchor);
    URL.revokeObjectURL(url);
}


// --------------------------------------------------------
// Add a line of text to the console
// --------------------------------------------------------
function appendConsoleText(text) {

    const output = document.getElementById('consoleOutput');
    output.value += '\n' + text;
}


// --------------------------------------------------------
// Begin monitoring the progress of a transaction
// --------------------------------------------------------
function startTransactionMonitor(transactionId, transactionType) {

    transactionLastUpdate = null;
    transactionStartedAt = null;

    function updateTimer() {
        setTransactionDuration();
        setLastTransactionUpdate();
    }

    clearTransactionTimer();
    updateTimer();

    stopTransactionMonitor();

    localStorage.setItem('active_transaction_id', transactionId);
    localStorage.setItem('active_transaction_type', transactionType);

    console.log('Start monitoring transaction ID:', transactionId);
    readTransactionState(updateTransactionProgress, transactionMonitorFailed);

    transactionAgeIntervalId = setInterval(updateTimer, 1000);
}


// --------------------------------------------------------
// End monitoring the progress of a transaction
// --------------------------------------------------------
function stopTransactionMonitor() {

    if (consoleRefreshIntervalId != -1) {

        clearInterval(consoleRefreshIntervalId);
        consoleRefreshIntervalId = -1;
    }
}


// --------------------------------------------------------
// Promised method called each time the monitoring
// retrieves the transaction state
// --------------------------------------------------------
function updateTransactionProgress(jsonResponse, transactionType) {

    console.log('Getting the transaction state');
    refreshMonitorConsole(jsonResponse);


    // Display the number of seconds since the last update
    transactionLastUpdate = new Date();
    setLastTransactionUpdate();


    // If the processing is completed...
    if (jsonResponse.state == 'Completed') {

        appendConsoleText(translationsbd['transactionSucceeded'][lang]);

        document.getElementById('consoleOutput').style.backgroundColor = '#4C9A2A';
        document.getElementById('navigatePrior').disabled = transactionType == 'BOOK-GENERATOR';
        document.getElementById('navigateNext').disabled = false;
        document.getElementById('navigateNext').style.backgroundColor = 'rgb(0, 80, 0)';

        clearTransactionTimer();
        console.log('Transaction processing completed');

        if (transactionType == 'FINETUNE-PROMPT') {

            subjects = {
                user: getLocalStorageItem(dataPrefixTopic + 'txtSubject', ''),
                assistants: jsonResponse.prompts
            }

        } else if (transactionType == 'BOOK-STRUCTURE') {

            bookStructure = jsonResponse.structure;

            bookStructure.sections.unshift({ title: 'Introduction', chapters: [{ title: 'Introduction' }], relatedContents: [] }); // Add intro at beginning
            bookStructure.sections.push({ title: 'Conclusion', chapters: [{ title: 'Conclusion' }], relatedContents: [] }) // Add conclusion at end

        } else if (transactionType == 'BOOK-DEEPER-STRUCTURE') {

            bookStructure = jsonResponse.structure;

            bookStructure.sections.unshift({ title: 'Introduction', chapters: [{ title: 'Introduction' }], relatedContents: [] }); // Add intro at beginning
            bookStructure.sections.push({ title: 'Conclusion', chapters: [{ title: 'Conclusion' }], relatedContents: [] }) // Add conclusion at end

        } else if (transactionType == 'BOOK-GENERATOR' || transactionType == 'BOOK-DEEPER-GENERATOR'
            || transactionType == 'BOOK-REGENERATION') {

            bookgeneratedbid = jsonResponse.id;

        } else if (transactionType == 'BOOK-EXAM') {

            examgeneratedeid = jsonResponse.id;
        }

        navigateView('next');
    }
}


// --------------------------------------------------------
// Set the transaction duration from the creation time
// --------------------------------------------------------
function setTransactionDuration() {

    if (transactionStartedAt == null)
        return;

    // Calculate the elapsed time
    let currentTime = new Date();
    let elapsedSeconds = Math.floor((currentTime - transactionStartedAt) / 1000);

    // Format 00:00
    let minutes = Math.floor(elapsedSeconds / 60);
    let secs = elapsedSeconds % 60;
    let duration = `${minutes.toString().padStart(2, '0')}:${secs.toString().padStart(2, '0')}`;

    const timer = document.getElementById('consoleTimer');
    timer.innerText = translationsbd['elapsedTime'][lang] + `: ${duration}`;
}


// --------------------------------------------------------
// Display the number of seconds since the last update
// --------------------------------------------------------
function setLastTransactionUpdate() {

    if (transactionLastUpdate == null)
        return;

    const elapsedMilliseconds = new Date() - transactionLastUpdate;
    const elapsedSeconds = Math.trunc(elapsedMilliseconds / 1000);

    let text;

    if (elapsedSeconds > 1)
        text = translationsbd['consoleServerUpdate'][lang].replace('{seconds}', elapsedSeconds).replace('{plurial}', 's');
    else
        text = translationsbd['consoleServerUpdate'][lang].replace('{seconds}', elapsedSeconds).replace('{plurial}', '');

    const serverUpdate = document.getElementById('consoleServerUpdate');
    serverUpdate.innerText = text;
}


// --------------------------------------------------------
// Promised method called if the monitoring retrieval of 
// the transaction state has failed.
// --------------------------------------------------------
function transactionMonitorFailed(jsonResponse, transactionType) {

    console.warn('Transaction processing failed ' + transactionType);
    console.warn(jsonResponse);

    if (jsonResponse && jsonResponse.logs)
        refreshMonitorConsole(jsonResponse);

    appendConsoleText(translationsbd['transactionFailed'][lang]);

    document.getElementById('consoleOutput').style.backgroundColor = '#cc4400';
    document.getElementById('navigatePrior').disabled = false;

    clearTransactionTimer();
}


// --------------------------------------------------------
// Replace the contents of the console with the given logs.
// --------------------------------------------------------
function refreshMonitorConsole(transaction) {

    const div = document.getElementById('consoleOutput');
    let multiline = null;

    transaction.logs.forEach(function (element) {

        if (multiline == null)
            multiline = element;
        else
            multiline += '\n' + element;
    });

    div.value = multiline;
    div.scrollTop = div.scrollHeight;


    if (transactionStartedAt == null) {
        transactionStartedAt = new Date(new Date() - (transaction.elapsedSeconds * 1000));
    }
}


// --------------------------------------------------------
// Stop processing the transaction timer
// --------------------------------------------------------
function clearTransactionTimer() {

    if (transactionAgeIntervalId != -1) {

        clearInterval(transactionAgeIntervalId);
        transactionAgeIntervalId = -1;
        transactionStartedAt = null;
    }
}


// --------------------------------------------------------
// Stop monitoring the active transaction. The transaction
// will be processed whether the monitoring is active or not.
// --------------------------------------------------------
function abortConsole() {

    localStorage.removeItem('active_transaction_id');
    localStorage.removeItem('active_transaction_type');

    clearTransactionTimer();
    currentView = -1;
    setInitialView();
}
