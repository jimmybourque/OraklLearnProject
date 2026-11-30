var currentView = -1;
var viewPipeline = null;
var viewPipelineBookGen = null;
var viewPipelineBookRegen = null;
var viewPipelineBookDeep = null;
var viewPipelineExamGen = null;
var afterProfileObservers = [];
var navigationInProgress = false;


// ----------------------------------------------------------
// Load data after all files are loaded
// ----------------------------------------------------------
window.addEventListener("load", function () {

    (async () => {

        switchLanguage();
        setViewPipeline();

        buildTopMenu('bookgenerator');

        document.getElementById('navigatePrior').innerText = translationsbd['previousNavig'][lang];
        document.getElementById('navigateNext').innerText = translationsbd['nextNavig'][lang];
        document.getElementById('navigateAbort').innerText = translationsbd['abortNavig'][lang];

        setInitialView();
        await loadUserProfile();
        afterProfileObservers.forEach(func => func());
    })();
});


// ----------------------------------------------------------
// Set the pipeline from active transaction, requested one, 
// or fallback to default.
// ----------------------------------------------------------
function setViewPipeline() {

    initViewPipelines();

    let transactionType = localStorage.getItem('active_transaction_type');
    let transactionId = localStorage.getItem('active_transaction_id');

    console.log('Transaction type=' + transactionType + ', id=' + transactionId);

    // Transaction ID and type must both be defined.
    // If either is invalid or undefined, both are cleared.
    if ((transactionType != null && transactionType != 'undefined' > 20) ^
        (transactionId != null && transactionId != 'undefined' > 20)) {

        console.log('Transaction cleared due to detected inconsistency.');
        localStorage.removeItem('active_transaction_type');
        localStorage.removeItem('active_transaction_id');
    }

    let pipeline = getQueryParam('p');


    // -------------------------------------------------------------------------
    // Warn the user if the active pipeline differs from the query string value
    function displayNotice(adjustedPipeline) {

        /*
            NEW-GEN-PROCESS        
            1. Append the description of the expected pipeline as defined by the query string.
            2. Include the active pipeline currently in use for this transaction.
        */

        if (pipeline == '')
            return; // No pipeline specified from the query string

        let expectedPipeline = translationsbd['pipelineUnknown'][lang];

        if (pipeline == 'bookgen')
            expectedPipeline = translationsbd['pipelineBookGenerator'][lang];
        else if (pipeline == 'bookmedia')
            expectedPipeline = translationsbd['pipelineBookMedia'][lang];
        else if (pipeline == 'bookdeep')
            expectedPipeline = translationsbd['pipelineBookDeeper'][lang];
        else if (pipeline == 'examgen')
            expectedPipeline = translationsbd['pipelineExamGenerator'][lang];

        let activePipeline = translationsbd['pipelineUnknown'][lang];

        if (adjustedPipeline == 'bookgen')
            activePipeline = translationsbd['pipelineBookGenerator'][lang];
        if (adjustedPipeline == 'bookmedia')
            activePipeline = translationsbd['pipelineBookMedia'][lang];
        else if (adjustedPipeline == 'bookdeep')
            activePipeline = translationsbd['pipelineBookDeeper'][lang];
        else if (adjustedPipeline == 'examgen')
            activePipeline = translationsbd['pipelineExamGenerator'][lang];

        if (pipeline != adjustedPipeline) {

            // The {expected} cannot be displayed because a transaction is active for the {active}.
            let line1 = translationsbd['switchedPipelineWarning1'][lang]
                .replace('{expected}', expectedPipeline.toLowerCase())
                .replace('{active}', activePipeline.toLowerCase())

            let line2 = translationsbd['switchedPipelineWarning2'][lang];

            consoleOnceWarningMessage = `${line1} ${line2}`;
        }
    }


    if (transactionType != null) {

        // If an active transaction exists, the pipeline linked to that transaction takes precedence.
        let message = 'Linked transaction\'s pipeline set: ';

        /*
            NEW-GEN-PROCESS # If a transaction is active
            1. Configure the pipeline flow.
            2. Set the style ID, which determines the environment's color scheme.
        */

        if (['FINETUNE-PROMPT', 'BOOK-STRUCTURE', 'BOOK-GENERATOR'].includes(transactionType)) {

            viewPipeline = viewPipelineBookGen;
            viewStyle = 'style1';

            console.log(message + 'viewPipelineBookGen');
            displayNotice('bookgen');

        } else if (['BOOK-DEEPER-STRUCTURE', 'BOOK-DEEPER-GENERATOR'].includes(transactionType)) {

            viewPipeline = viewPipelineBookDeep;
            viewStyle = 'style3';

            console.log(message + 'viewPipelineBookDeep');
            displayNotice('bookdeep');

        } else if (['BOOK-REGENERATION'].includes(transactionType)) {

            viewPipeline = viewPipelineBookRegen;
            viewStyle = 'style1';

            console.log(message + 'viewPipelineBookRegen');
            displayNotice('bookmedia');

        } else if (['BOOK-EXAM'].includes(transactionType)) {

            viewPipeline = viewPipelineExamGen;
            viewStyle = 'style2';

            console.log(message + 'viewPipelineExamGen');
            displayNotice('examgen');

        } else { // Default

            viewPipeline = viewPipelineBookGen;
            viewStyle = 'style1';

            console.log(message + 'viewPipelineBookGen (default)');
        }

    } else if (pipeline != null) {

        /*
            NEW-GEN-PROCESS # If no transaction is active
            1. Configure the pipeline flow.
            2. Set the style ID, which determines the environment's color scheme.
        */

        // Assign the requested pipeline.
        let message = 'Pipeline configured based on query string parameter: ';

        if (pipeline == 'bookgen') {

            viewPipeline = viewPipelineBookGen;
            viewStyle = 'style1';

            console.log(message + 'viewPipelineBookGen');

        } else if (pipeline == 'bookmedia') {

            viewPipeline = viewPipelineBookRegen;
            viewStyle = 'style1';

            console.log(message + 'viewPipelineBookRegen');

        } else if (pipeline == 'bookdeep') {

            viewPipeline = viewPipelineBookDeep;
            viewStyle = 'style3';

            console.log(message + 'viewPipelineBookDeep');

        } else if (pipeline == 'examgen') {

            viewPipeline = viewPipelineExamGen;
            viewStyle = 'style2';

            console.log(message + 'viewPipelineExamGen');

        } else { // Default

            viewPipeline = viewPipelineBookGen;
            viewStyle = 'style1';
            console.log(message + 'viewPipelineBookGen (default)');
        }

    } else { // Default

        viewPipeline = viewPipelineBookGen;
        viewStyle = 'style1';

        console.log('Pipeline set by default: viewPipelineBookGen (default)');
    }
}


// ----------------------------------------------------------
// Initializes the view based on transaction data stored in 
// localStorage. If a valid transaction type is found, it 
// renders the corresponding view; otherwise, it navigates 
// to the next view.
// ----------------------------------------------------------
function setInitialView() {

    let transactionType = localStorage.getItem('active_transaction_type');
    let transactionId = localStorage.getItem('active_transaction_id');

    if (transactionType != null && transactionType != 'undefined' > 20) {

        let index = viewPipeline.findIndex(view => view.transactionType === transactionType);

        if (index > 0) {

            console.log('Console view restored with the active transaction');

            currentView = index;
            var params = viewPipeline[currentView].renderingParams;
            viewPipeline[currentView].rendering.forEach(func => view.appendChild(func(params)));
            updateNavigationStates();
            startTransactionMonitor(transactionId, transactionType);

        } else {

            console.log('Console view could not be found for the active transaction');

            localStorage.removeItem('active_transaction_type');
            localStorage.removeItem('active_transaction_id');

            // There is an inconsistent state, reset to the default view
            navigateView('next');
        }
    }
    else
        navigateView('next');
}


function initViewPipelines() {

    const genereateBook = () => transactionGenBook('BOOK-GENERATOR');
    const generateDeeperBook = () => transactionGenBook('BOOK-DEEPER-GENERATOR');

    /*
        NEW-GEN-PROCESS    
        1. Define and initialize the pipeline configuration.
    */

    viewPipelineBookGen = [
        {
            view: 'welcome',
            transactionType: '',
            rendering: [renderWelcomeBookGenerator],
            renderingParams: [],
            actions: [],
            validation: [],
            saving: [resetBookGenDefaults],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-topic',
            transactionType: '',
            rendering: [renderBookTopic],
            renderingParams: [],
            actions: [],
            validation: [validBookTopicData],
            saving: [saveBookTopicData],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-settings-1',
            transactionType: '',
            rendering: [renderBookSettings, renderChapterSettings],
            renderingParams: [],
            actions: [],
            validation: [validBookSettingsData, validChapterSettingsData],
            saving: [saveBookSettingsData, saveChapterSettingsData],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-settings-2',
            transactionType: '',
            rendering: [renderBookAudioSettings, renderBookContextSettings],
            renderingParams: [],
            actions: [],
            validation: [validBookAudioSettingsData, validBookContextSettingsData],
            saving: [saveBookAudioSettingsData, saveBookContextSettingsData],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-topic-invoice',
            transactionType: '',
            rendering: [renderGenBookTopicInvoice],
            renderingParams: [],
            actions: [],
            validation: [validGenBookTopicInvoiceData],
            saving: [],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-topic-console',
            transactionType: 'FINETUNE-PROMPT',
            rendering: [renderConsole],
            renderingParams: ['topic'],
            actions: [transactionFinetunePrompt],
            validation: [],
            saving: [],
            navigation: { prior: false, next: false },
            skip: { prior: true, next: false }
        },
        {
            view: 'subject-select',
            transactionType: '',
            rendering: [renderSubjectSelect],
            renderingParams: [],
            actions: [],
            validation: [validUserSubjectData],
            saving: [saveUserSubjectData],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-structure-invoice',
            transactionType: '',
            rendering: [renderGenBookStructureInvoice],
            renderingParams: [],
            actions: [],
            validation: [validGenBookStructureInvoiceData],
            saving: [],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-structure-console',
            transactionType: 'BOOK-STRUCTURE',
            rendering: [renderConsole],
            renderingParams: ['structure'],
            actions: [transactionBookStructure],
            validation: [],
            saving: [],
            navigation: { prior: false, next: false },
            skip: { prior: true, next: false }
        },
        {
            view: 'book-structure',
            transactionType: '',
            rendering: [renderBookStructureEditor],
            renderingParams: [],
            actions: [],
            validation: [validBookStructureData],
            saving: [],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-invoice',
            transactionType: '',
            rendering: [renderGenBookInvoice],
            renderingParams: [],
            actions: [],
            validation: [validGenBookInvoiceData],
            saving: [],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-bookgen-console',
            transactionType: 'BOOK-GENERATOR',
            rendering: [renderConsole],
            renderingParams: ['bookgen'],
            actions: [genereateBook],
            validation: [],
            saving: [],
            navigation: { prior: false, next: false },
            skip: { prior: true, next: false }
        },
        {
            view: 'book-ready',
            transactionType: '',
            rendering: [renderBookReady],
            renderingParams: ['bookready'],
            actions: [],
            validation: [],
            saving: [],
            navigation: { prior: false, next: false },
            skip: { prior: true, next: false }
        }
    ];

    viewPipelineBookRegen = [
        {
            view: 'welcome',
            transactionType: '',
            rendering: [renderWelcomeBookMedia],
            renderingParams: [],
            actions: [],
            validation: [],
            saving: [],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'settings',
            transactionType: '',
            rendering: [renderRegenMediaBookSettings],
            renderingParams: [],
            actions: [],
            validation: [validMediaBookSettingsData],
            saving: [saveMediaBookSettingsData],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'invoice',
            transactionType: '',
            rendering: [renderRegenBookInvoice],
            renderingParams: [],
            actions: [],
            validation: [validRegenBookInvoiceData],
            saving: [],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'mediagen-console',
            transactionType: 'BOOK-REGENERATION',
            rendering: [renderConsole],
            renderingParams: ['bookmedia'],
            actions: [regenerateBook],
            validation: [],
            saving: [],
            navigation: { prior: false, next: false },
            skip: { prior: true, next: false }
        },
        {
            view: 'book-ready',
            transactionType: '',
            rendering: [renderBookReady],
            renderingParams: ['bookready'],
            actions: [],
            validation: [],
            saving: [],
            navigation: { prior: false, next: false },
            skip: { prior: true, next: false }
        }
    ]

    viewPipelineBookDeep = [
        {
            view: 'welcome',
            transactionType: '',
            rendering: [renderWelcomeBookDeeper],
            renderingParams: [],
            actions: [],
            validation: [],
            saving: [],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-deeper-warning',
            transactionType: '',
            rendering: [renderBookDeeperWarning],
            renderingParams: [],
            actions: [],
            validation: [validBookDeeperWarning],
            saving: [],
            navigation: { prior: true, next: true },
            skip: { prior: true, next: false }
        },
        {
            view: 'book-reference',
            transactionType: '',
            rendering: [renderBookRefDeeperBook],
            renderingParams: [],
            actions: [],
            validation: [validBookRefDeeperBookData],
            saving: [saveBookRefDeeperBookData],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-settings-1',
            transactionType: '',
            rendering: [renderBookSettings, renderChapterSettings],
            renderingParams: [],
            actions: [],
            validation: [validBookSettingsData, validChapterSettingsData],
            saving: [saveBookSettingsData, saveChapterSettingsData],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-settings-2',
            transactionType: '',
            rendering: [renderBookAudioSettings, renderBookContextSettings],
            renderingParams: [],
            actions: [],
            validation: [validBookAudioSettingsData, validBookContextSettingsData],
            saving: [saveBookAudioSettingsData, saveBookContextSettingsData],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-deeper-structure-invoice',
            transactionType: '',
            rendering: [renderGenBookDeeperStructureInvoice],
            renderingParams: [],
            actions: [],
            validation: [validGenBookDeeperStructureInvoiceData],
            saving: [saveGenBookDeeperUserInputs],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-deeper-structure-console',
            transactionType: 'BOOK-DEEPER-STRUCTURE',
            rendering: [renderConsole],
            renderingParams: ['structure'],
            actions: [transactionDeeperBookStructure],
            validation: [],
            saving: [],
            navigation: { prior: false, next: false },
            skip: { prior: true, next: false }
        },
        {
            view: 'book-structure',
            transactionType: '',
            rendering: [renderBookStructureEditor],
            renderingParams: [],
            actions: [],
            validation: [validBookStructureData],
            saving: [],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-invoice',
            transactionType: '',
            rendering: [renderGenBookInvoice],
            renderingParams: [],
            actions: [],
            validation: [validGenBookInvoiceData],
            saving: [],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-bookgen-console',
            transactionType: 'BOOK-DEEPER-GENERATOR',
            rendering: [renderConsole],
            renderingParams: ['bookgen'],
            actions: [generateDeeperBook],
            validation: [],
            saving: [],
            navigation: { prior: false, next: false },
            skip: { prior: true, next: false }
        },
        {
            view: 'book-ready',
            transactionType: '',
            rendering: [renderBookReady],
            renderingParams: ['bookready'],
            actions: [],
            validation: [],
            saving: [],
            navigation: { prior: false, next: false },
            skip: { prior: true, next: false }
        }
    ];

    viewPipelineExamGen = [
        {
            view: 'welcome',
            transactionType: '',
            rendering: [renderWelcomeExamGenerator],
            renderingParams: [],
            actions: [],
            validation: [],
            saving: [resetExamGenDefaults],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'book-reference',
            transactionType: '',
            rendering: [renderBookRefExam],
            renderingParams: [],
            actions: [],
            validation: [validBookRefExamData],
            saving: [saveBookRefExamData],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'question-types',
            transactionType: '',
            rendering: [renderExamQuestionHeader, renderExamQuestionLevel1, renderExamQuestionLevel2, renderExamQuestionLevel3],
            renderingParams: [],
            actions: [],
            validation: [validExamQuestionLevelsData],
            saving: [saveExamQuestionLevel1Data, saveExamQuestionLevel2Data, saveExamQuestionLevel3Data],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'settings',
            transactionType: '',
            rendering: [renderExamSettings],
            renderingParams: [],
            actions: [],
            validation: [],
            saving: [saveExamSettingsData],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'exam-invoice',
            transactionType: '',
            rendering: [renderGenExamInvoice],
            renderingParams: [],
            actions: [],
            validation: [validGenExamInvoiceData],
            saving: [],
            navigation: { prior: true, next: true },
            skip: { prior: false, next: false }
        },
        {
            view: 'exam-gen-console',
            transactionType: 'BOOK-EXAM',
            rendering: [renderConsole],
            renderingParams: ['examgen'],
            actions: [transactionGenExam],
            validation: [],
            saving: [],
            navigation: { prior: false, next: false },
            skip: { prior: true, next: false }
        },
        {
            view: 'exam-ready',
            transactionType: '',
            rendering: [renderExamReady],
            renderingParams: ['examready'],
            actions: [],
            validation: [],
            saving: [],
            navigation: { prior: false, next: false },
            skip: { prior: true, next: false }
        }
    ]
}


function viewRequiresFreshProfile(workingView) {

    if (!workingView || !workingView.view)
        return false;

    return workingView.view == 'welcome' || workingView.view.includes('invoice');
}


// ----------------------------------------------------------
// The user navigates to the previous or next view
// ----------------------------------------------------------
async function navigateView(direction) {

    if (navigationInProgress)
        return;

    navigationInProgress = true;

    const view = document.getElementById('view');

    try {

        // Save the current data-context
        if (currentView >= 0) {

            if (direction == 'next' &&
                viewPipeline[currentView].validation.length > 0 &&
                !viewPipeline[currentView].validation.every(func => func() === true)) {

                return;
            }

            viewPipeline[currentView].saving.forEach(func => func());
        }

        scaleToView(direction, viewPipeline);

        console.log('current view: ' + currentView);
        const workingView = viewPipeline[currentView];

        if (viewRequiresFreshProfile(workingView))
            await loadUserProfile();

        // Render the new view
        view.innerHTML = '';

        var params = workingView.renderingParams;
        workingView.rendering.forEach(func => view.appendChild(func(params)));

        workingView.actions.forEach(func => func());

        updateNavigationStates();
    }
    finally {
        navigationInProgress = false;
    }
}


// ----------------------------------------------------------
// Update the state of the buttons and the visible part of the view
// ----------------------------------------------------------
function updateNavigationStates() {

    const workingView = viewPipeline[currentView];

    // Offer the user to cancel the transaction monitoring
    if (workingView.transactionType != '')
        document.getElementById('navigateAbort').style.display = '';
    else
        document.getElementById('navigateAbort').style.display = 'none';

    // Sometimes, the previous and next buttons cannot be active depending on the view
    document.getElementById('navigatePrior').disabled = !workingView.navigation.prior || currentView == 0;
    document.getElementById('navigatePrior').style.backgroundColor = null;

    document.getElementById('navigateNext').disabled = !workingView.navigation.next || currentView == viewPipeline.length - 1;
    document.getElementById('navigateNext').style.backgroundColor = null;


    window.scrollTo(0, 0);
    view.scrollTo(0, 0);
}


// ----------------------------------------------------------
// Change the view to the next or the previous one
// ----------------------------------------------------------
function scaleToView(direction, pipeline) {

    if (direction == 'prior') {

        currentView = currentView - 1;

        while (pipeline[currentView].skip.prior) {
            currentView = currentView - 1;
        }

    } else if (direction == 'next') {

        currentView = currentView + 1;

        while (pipeline[currentView].skip.next) {
            currentView = currentView + 1;
        }

    } else
        throw new Error(`Unsupported direction '${direction}`);
}


// ----------------------------------------------------------
// Create the container for user settings
// ----------------------------------------------------------
function createUserInputsView(textId) {

    const container = document.createElement('div');
    container.classList.add('option-group');
    container.classList.add('no-select');

    if (viewStyle == 'style1') {
        container.style.backgroundColor = style1Bg;
        container.style.boxShadow = `1px 1px 3px ${style1Shadow}`;
        container.style.border = `2px solid ${style1Border}`;
    } else if (viewStyle == 'style2') {
        container.style.backgroundColor = style2Bg;
        container.style.boxShadow = `1px 1px 3px ${style2Shadow}`;
        container.style.border = `2px solid ${style2Border}`;
    } else if (viewStyle == 'style3') {
        container.style.backgroundColor = style3Bg;
        container.style.boxShadow = `1px 1px 3px ${style3Shadow}`;
        container.style.border = `2px solid ${style3Border}`;
    }

    setUserInputsView(container, textId);

    return container;
}


// ----------------------------------------------------------
// Create the container for user settings
// ----------------------------------------------------------
function setUserInputsView(container, textId, useSplitter = true) {

    const header = document.createElement('div');
    header.classList.add('header-name');
    header.innerText = translationsbd[textId][lang];
    container.appendChild(header);

    if (useSplitter == true)
        container.appendChild(document.createElement('hr'));
    else
        header.style.marginBottom = '10px';
}


// ----------------------------------------------------------
// Create and return a text-box user-input
// ----------------------------------------------------------
function createInputTextarea(inputId, languageId, maxWidth, maxLength, height, isZone) {

    const container = document.createElement('div');
    container.classList.add('user-input');

    if (isZone) container.classList.add('zone');

    const label = document.createElement('div');
    label.classList.add('label');
    label.innerText = translationsbd[languageId].label[lang];
    container.appendChild(label);

    const description = document.createElement('div');
    description.classList.add('description');
    description.innerText = translationsbd[languageId].description[lang];
    container.appendChild(description);

    const textArea = document.createElement('textarea');
    textArea.id = inputId;
    textArea.style.width = '100%';
    textArea.style.maxWidth = maxWidth;
    textArea.style.height = height;
    textArea.maxLength = maxLength;
    container.appendChild(textArea);

    const error = document.createElement('div');
    error.classList.add('error-input-message');
    error.id = `${inputId}-error`;
    error.style.marginTop = '-5px';
    error.style.marginBottom = '5px';
    error.style.width = 'calc(100% - 3px)';
    error.style.maxWidth = `calc(${maxWidth} - 3px)`;
    container.appendChild(error);

    const remaining = appendRemainingChars(container, maxLength, textArea);
    remaining.style.backgroundColor = 'transparent';

    return container;
}


// ----------------------------------------------------------
// Create and return a text-box user-input
// ----------------------------------------------------------
function createInputText(inputId, languageId, maxWidth, maxLength, isZone, buttonLabelId = null, buttonPromise = null) {

    const container = document.createElement('div');
    container.classList.add('user-input');

    if (isZone) container.classList.add('zone');

    const label = document.createElement('div');
    label.classList.add('label');
    label.innerText = translationsbd[languageId].label[lang];
    container.appendChild(label);

    const description = document.createElement('div');
    description.classList.add('description');
    description.innerText = translationsbd[languageId].description[lang];
    container.appendChild(description);

    const parentInput = document.createElement('div');
    parentInput.classList.add('input-parent');
    container.appendChild(parentInput);

    const input = document.createElement('input');
    input.id = inputId;
    input.type = 'text';
    input.style.width = '100%';
    input.style.maxWidth = maxWidth;
    input.maxLength = maxLength;
    parentInput.appendChild(input);

    const error = document.createElement('div');
    error.classList.add('error-input-message');
    error.id = `${inputId}-error`;
    error.style.width = 'calc(100% - 3px)';
    error.style.maxWidth = `calc(${maxWidth} - 3px)`;
    parentInput.appendChild(error);

    return container;
}


// ----------------------------------------------------------
// Create and return a label with a header
// ----------------------------------------------------------
function createReadOnlyText(inputId, languageId, maxWidth, isZone) {

    const container = document.createElement('div');
    container.classList.add('user-input');

    if (isZone) container.classList.add('zone');

    const label = document.createElement('div');
    label.classList.add('label');
    label.innerText = translationsbd[languageId].label[lang];
    container.appendChild(label);

    const valueContainer = document.createElement('div');
    container.appendChild(valueContainer);

    const value = document.createElement('span');
    value.id = inputId;
    value.classList.add('deep-book-title');
    value.style.width = 'calc(100% - 10px)';
    value.style.maxWidth = maxWidth;
    valueContainer.appendChild(value);

    return container;
}


// ----------------------------------------------------------
// Prevent signed or decimal values in unsigned numeric fields.
// ----------------------------------------------------------
function bindUnsignedNumericInput(input) {

    input.step = 1;
    input.inputMode = 'numeric';
    input.setAttribute('inputmode', 'numeric');
    input.pattern = '[0-9]*';

    input.addEventListener('keydown', (event) => {
        if (event.key === '-' || event.key === '+' || event.key === '.' || event.key.toLowerCase() === 'e')
            event.preventDefault();
    });

    input.addEventListener('input', () => {
        input.value = input.value.replace(/\D/g, '');
    });
}


// ----------------------------------------------------------
// Create and return a numeric user-input
// ----------------------------------------------------------
function createInputNumeric(inputId, languageId, width, min, max, isZone) {

    const container = document.createElement('div');
    container.classList.add('user-input');

    if (isZone) container.classList.add('zone');

    const label = document.createElement('div');
    label.classList.add('label');
    label.innerText = translationsbd[languageId].label[lang];
    container.appendChild(label);

    const description = document.createElement('div');
    description.classList.add('description');
    description.innerText = translationsbd[languageId].description[lang];
    container.appendChild(description);

    const input = document.createElement('input');
    input.id = inputId;
    input.type = 'number';
    input.style.width = width;
    input.min = min;
    input.max = max;
    if (Number(min) >= 0)
        bindUnsignedNumericInput(input);
    container.appendChild(input);

    const error = document.createElement('div');
    error.classList.add('error-input-message');
    error.id = `${inputId}-error`;
    error.style.width = `calc(${width} - 3px)`;
    container.appendChild(error);

    return container;
}


// ----------------------------------------------------------
// Create and return a checkbox user-input
// ----------------------------------------------------------
function createInputCheckboxWithSelect(inputId, languageId, width, options, isChecked, selection) {

    const container = document.createElement('div');
    container.classList.add('user-input');

    const row = document.createElement('div');
    row.style.display = 'flex';
    row.style.flexDirection = 'row';
    row.style.gap = '10px';
    container.appendChild(row);


    // Checkbox container
    const checkbox = document.createElement('div');
    checkbox.style.width = width;
    checkbox.classList.add('user-checkbox');
    row.appendChild(checkbox);

    const checkboxInput = document.createElement('input');
    checkboxInput.type = 'checkbox';
    checkboxInput.id = `chk${inputId}`;
    checkboxInput.name = checkboxInput.id;
    checkboxInput.checked = isChecked;
    checkbox.appendChild(checkboxInput);

    const checkboxLabel = document.createElement('label');
    checkboxLabel.htmlFor = checkboxInput.name;
    checkboxLabel.innerText = translationsbd[languageId].checkboxLabel[lang];
    checkbox.appendChild(checkboxLabel);


    // Select container
    const select = document.createElement('div');
    select.style.width = width;
    select.classList.add('user-checkbox-select');
    row.appendChild(select);

    const selectInput = document.createElement('select');
    selectInput.id = `sel${inputId}`;
    selectInput.name = selectInput.id;
    selectInput.disabled = !isChecked;
    select.appendChild(selectInput);

    options.forEach(value => {
        const option = document.createElement('option');
        option.value = value;
        option.text = value;
        selectInput.appendChild(option);
    });
    selectInput.value = selection;

    const selectLabel = document.createElement('label');
    selectLabel.htmlFor = selectInput.name;
    selectLabel.innerText = translationsbd[languageId].selectLabel[lang];
    selectLabel.disabled = !isChecked;
    select.appendChild(selectLabel);


    checkbox.addEventListener('input', (e) => {
        selectInput.disabled = !checkboxInput.checked;
        selectLabel.disabled = !checkboxInput.checked;
    });


    // Explanation
    const description = document.createElement('div');
    description.classList.add('description');
    description.innerText = translationsbd[languageId].description[lang];
    container.appendChild(description);

    return container;
}


// ----------------------------------------------------------
// Create and return a checkbox user-input
// ----------------------------------------------------------
function createInputCheckbox(inputId, languageId, width, isZone) {

    const container = document.createElement('div');
    container.classList.add('user-input');

    if (isZone) container.classList.add('zone');

    const checkbox = document.createElement('div');
    checkbox.style.width = width;
    checkbox.classList.add('user-checkbox');
    container.appendChild(checkbox);

    const input = document.createElement('input');
    input.type = 'checkbox';
    input.id = inputId;
    input.name = inputId;
    checkbox.appendChild(input);

    const label = document.createElement('label');
    label.htmlFor = inputId;
    label.innerText = translationsbd[languageId].label[lang];
    checkbox.appendChild(label);

    const description = document.createElement('div');
    description.classList.add('description');
    description.innerText = translationsbd[languageId].description[lang];
    container.appendChild(description);

    return container;
}


// ----------------------------------------------------------
// Create and return a select-box user-input
// ----------------------------------------------------------
function createInputSelect(inputId, languageId, maxWidth, isZone) {

    const container = document.createElement('div');
    container.classList.add('user-input');

    if (isZone) container.classList.add('zone');

    const label = document.createElement('div');
    label.classList.add('label');
    label.innerText = translationsbd[languageId].label[lang];
    container.appendChild(label);

    const description = document.createElement('div');
    description.classList.add('description');
    description.innerText = translationsbd[languageId].description[lang];
    container.appendChild(description);

    const select = document.createElement('select');
    select.id = inputId;
    select.style.width = '100%';
    select.style.maxWidth = maxWidth;

    container.appendChild(select);

    translationsbd[languageId].options[lang].forEach(keyValue => {

        const option = document.createElement('option');
        option.value = keyValue[0] != '' ? keyValue[0] : keyValue[1];
        option.text = keyValue[1];
        select.appendChild(option);
    });

    const error = document.createElement('div');
    error.classList.add('error-input-message');
    error.id = `${inputId}-error`;
    error.style.width = `calc(100% - 3px)`;
    container.appendChild(error);

    return container;
}
