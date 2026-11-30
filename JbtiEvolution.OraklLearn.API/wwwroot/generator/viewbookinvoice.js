var invoicePresentedItems = null;
var invoicePresentedCost = null;
var invoicePresentedChapterCount = null;

// The browser must display and submit the same whole-credit amount that the server validates.
function calculateChargedCost(calculatedCost) {

    const minimum = Number(profile?.finance?.costing?.minimum);
    const cost = Number(calculatedCost);

    if (!Number.isFinite(minimum) || !Number.isFinite(cost))
        throw new Error('The costing profile contains an invalid amount.');

    return Math.ceil(Math.max(minimum, cost));
}


// ----------------------------------------------
// Create the view for the invoice to generate
// multimedia content of the book.
// ----------------------------------------------
function renderRegenBookInvoice() {

    existingBookStructure = JSON.parse(localStorage.getItem(dataTransitPrefix + 'bookDefinition'));

    // Create items and total visual sections
    const obj = createInvoiceBody('viewInvoiceOptions', 'invoiceBookMediaGenerateDesc');
    const container = obj[0];
    const itemsContainer = obj[1];

    var items = [];
    const costing = profile.finance.costing;
    const clonedSections = JSON.parse(JSON.stringify(existingBookStructure.sections));

    // We remove the introduction and conclusion as they are excluded from the calculation.
    clonedSections.shift();
    clonedSections.pop();

    let verbosity = 2;


    // Calculate structure sizing
    let sectionCount = clonedSections.length;

    let chapterCount = 0;
    for (let sections of clonedSections)
        chapterCount += sections.chapters.length;


    if (getLocalStorageItem(dataBookRegenPrefix + 'chkBookImage', false) == 'true') {

        let itemName = translationsbd['invoiceBookImage'][lang];
        const item = calculate("BOOK-IMAGE", 1, costing.imageBook);
        items.push(item);
        AppendInvoiceItem(itemsContainer, itemName, item.unitQuantity, item.unitCost, item.total);
    }

    if (getLocalStorageItem(dataBookRegenPrefix + 'chkAudioBook', false) == 'true') {

        let itemName = translationsbd['invoiceSectionAudio'][lang];
        const item = calculate("SECTION-AUDIO", sectionCount, costing.sectionAudio);
        items.push(item);
        AppendInvoiceItem(itemsContainer, itemName, item.unitQuantity, item.unitCost, item.total);
    }

    if (getLocalStorageItem(dataBookRegenPrefix + 'chkAudioBook', false) == 'true') {

        let itemName = translationsbd['invoiceChapterAudio'][lang];
        const item = calculate("CHAPTER-AUDIO", chapterCount, costing.chapterAudioBase, costing.chapterAudioLevel, verbosity);
        items.push(item);
        AppendInvoiceItem(itemsContainer, `${itemName}`, item.unitQuantity, item.unitCost, item.total);
    }

    if (getLocalStorageItem(dataBookRegenPrefix + 'chkChapterImages', false) == 'true') {

        let itemName = translationsbd['invoiceChapterImages'][lang];
        const item = calculate("CHAPTER-IMAGE", chapterCount, costing.chapterImage);
        items.push(item);
        AppendInvoiceItem(itemsContainer, itemName, item.unitQuantity, item.unitCost, item.total);
    }

    // Using edited text
    let itemName = translationsbd['invoiceEditedText'][lang];
    const item = calculate("EDITED-TEXT", 1, 0);
    items.push(item);
    AppendInvoiceItem(itemsContainer, itemName, item.unitQuantity, item.unitCost, item.total);


    const calculatedTotal = items.reduce((accumulator, item) => accumulator + item.total, 0);
    const total = calculateChargedCost(calculatedTotal);

    appendInvoiceTotal(container, total, 'chkBookRegenGenInvoiceAccept',
        descriptionId = null,
        warningId = 'invoiceWarning');

    invoicePresentedItems = items;
    invoicePresentedCost = total;

    return container;
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validRegenBookInvoiceData() {

    const accept = document.getElementById('chkBookRegenGenInvoiceAccept');

    if (!accept.checked) {
        let error = translationsbd['invoiceNotAccepted'][lang];
        markMissingCheckes([accept], error);
        return false;
    }

    return true;
}


// ----------------------------------------------
// Create the view for the invoice to generate 
// an exam based on a book content.
// ----------------------------------------------
function renderGenExamInvoice() {

    const obj = createInvoiceBody('viewInvoiceOptions', 'invoiceGenExamDesc');
    const container = obj[0];
    const items = obj[1];


    let blockCost = profile.finance.costing.exam25Questions;
    let chapterCost = profile.finance.costing.examChapter;
    let blockSize = 25;


    let chapterCount = existingBookStructure.sections.reduce((count, section) => count + (section.chapters?.length || 0), 0);
    let questionCount = getLocalStorageItem(dataExamSettingsPrefix + 'selExamQuestionCount', 'INVALID_VALUE');
    const blockCount = Math.ceil(questionCount / 25);


    const chapterTotal = Math.ceil(chapterCost * chapterCount);
    const chapterItem = translationsbd['examGenChapterItem'][lang];
    AppendInvoiceItem(items, chapterItem, chapterCount, chapterCost, chapterTotal);

    const blockTotal = Math.ceil(blockCost * blockCount);
    const blockItem = translationsbd['examGenBlocItem'][lang].replace('{blocks}', blockSize).replace('{questions}', questionCount);
    AppendInvoiceItem(items, blockItem, blockCount, blockCost, blockTotal);

    const total = calculateChargedCost(chapterTotal + blockTotal);

    appendInvoiceTotal(container, total, 'chkExamInvoiceAccept',
        descriptionId = 'invoiceExamGen',
        warningId = null);

    invoicePresentedChapterCount = chapterCount;
    invoicePresentedCost = total;

    return container;
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validGenExamInvoiceData() {

    const accept = document.getElementById('chkExamInvoiceAccept');

    if (!accept.checked) {
        let error = translationsbd['invoiceNotAccepted'][lang];
        markMissingCheckes([accept], error);
        return false;
    }

    return true;
}


// ----------------------------------------------
// Create the view for the invoice to generate 
// the optimized topic choices
// ----------------------------------------------
function renderGenBookTopicInvoice() {

    const obj = createInvoiceBody('viewInvoiceOptions', 'invoiceBookTopicDesc');
    const container = obj[0];
    const items = obj[1];

    const calculatedTotal = profile.finance.costing.finetune;
    const total = calculateChargedCost(calculatedTotal);

    AppendInvoiceItem(items, translationsbd['optimizeBookTopicItem'][lang], 1, calculatedTotal, calculatedTotal);

    appendInvoiceTotal(container, total, 'chkBookTopicInvoiceAccept',
        descriptionId = 'invoiceBookTopic',
        warningId = null);

    invoicePresentedCost = total;

    return container;
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validGenBookTopicInvoiceData() {

    const accept = document.getElementById('chkBookTopicInvoiceAccept');

    if (!accept.checked) {
        let error = translationsbd['invoiceNotAccepted'][lang];
        markMissingCheckes([accept], error);
        return false;
    }

    return true;
}


// ----------------------------------------------
// Create the view for the invoice to generate the book's structure
// ----------------------------------------------
function renderGenBookStructureInvoice() {

    const obj = createInvoiceBody('viewInvoiceOptions', 'invoiceBookStructureDesc');
    const container = obj[0];
    const items = obj[1];

    const calculatedTotal = profile.finance.costing.bookStructure;
    const total = calculateChargedCost(calculatedTotal);

    AppendInvoiceItem(items, translationsbd['structureBookItem'][lang], 1, calculatedTotal, calculatedTotal);

    appendInvoiceTotal(container, total, 'chkBookStructInvoiceAccept',
        descriptionId = 'invoiceBookStructure',
        warningId = null);

    invoicePresentedCost = total;

    return container;
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validGenBookStructureInvoiceData() {

    const accept = document.getElementById('chkBookStructInvoiceAccept');

    if (!accept.checked) {
        let error = translationsbd['invoiceNotAccepted'][lang];
        markMissingCheckes([accept], error);
        return false;
    }

    return true;
}


// ----------------------------------------------
// Create the view for the invoice to generate the 
// deeper book's structure.
// ----------------------------------------------
function renderGenBookDeeperStructureInvoice() {

    const obj = createInvoiceBody('viewInvoiceOptions', 'invoiceBookDeeperStructureDesc');
    const container = obj[0];
    const items = obj[1];

    const calculatedTotal = profile.finance.costing.deepStructure;
    const total = calculateChargedCost(calculatedTotal);

    AppendInvoiceItem(items, translationsbd['structureBookItem'][lang], 1, calculatedTotal, calculatedTotal);

    appendInvoiceTotal(container, total, 'chkBookStructInvoiceAccept',
        descriptionId = 'invoiceBookStructure',
        warningId = null);

    invoicePresentedCost = total;

    return container;
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validGenBookDeeperStructureInvoiceData() {

    const accept = document.getElementById('chkBookStructInvoiceAccept');

    if (!accept.checked) {
        let error = translationsbd['invoiceNotAccepted'][lang];
        markMissingCheckes([accept], error);
        return false;
    }

    return true;
}


// ----------------------------------------------
// Create the view for the invoice to generate the book.
// ----------------------------------------------
function renderGenBookInvoice() {

    // Create items and total visual sections
    const obj = createInvoiceBody('viewInvoiceOptions', 'invoiceBookGenerateDesc');
    const container = obj[0];
    const itemsContainer = obj[1];

    var items = [];
    const costing = profile.finance.costing;
    const clonedSections = JSON.parse(JSON.stringify(bookStructure.sections));
    let verbosity = getLocalStorageItem(dataBookPrefix1 + 'selVerbosity', 2);

    // We remove the introduction and conclusion as they are excluded from the calculation.
    clonedSections.shift();
    clonedSections.pop();


    // Calculate structure sizing
    let sectionCount = clonedSections.length;

    let chapterCount = 0;
    for (let sections of clonedSections)
        chapterCount += sections.chapters.length;


    if (getLocalStorageItem(dataBookPrefix1 + 'chkBookImage', false) == 'true') {

        let itemName = translationsbd['invoiceBookImage'][lang];
        const item = calculate("BOOK-IMAGE", 1, costing.imageBook);
        items.push(item);
        AppendInvoiceItem(itemsContainer, itemName, item.unitQuantity, item.unitCost, item.total);
    }

    { // Section text
        let itemName = translationsbd['invoiceSectionText'][lang];
        const item = calculate("SECTION-TEXT", sectionCount, costing.sectionText);
        items.push(item);
        AppendInvoiceItem(itemsContainer, itemName, item.unitQuantity, item.unitCost, item.total);
    }

    if (getLocalStorageItem(dataBookPrefix2 + 'chkAudioBook', false) == 'true') {

        let itemName = translationsbd['invoiceSectionAudio'][lang];
        const item = calculate("SECTION-AUDIO", sectionCount, costing.sectionAudio);
        items.push(item);
        AppendInvoiceItem(itemsContainer, itemName, item.unitQuantity, item.unitCost, item.total);
    }

    if (getLocalStorageItem(dataBookPrefix1 + 'chkQuiz', true) == 'true') {

        let itemName = translationsbd['invoiceSectionQuiz'][lang];
        const item = calculate("SECTION-QUIZ", sectionCount, costing.sectionQuiz);
        items.push(item);
        AppendInvoiceItem(itemsContainer, itemName, item.unitQuantity, item.unitCost, item.total);
    }

    { // Chapter text

        let itemName = translationsbd['invoiceChapterContent'][lang];
        let verboseLabel = translationsbd['selectVerbosity'].options[lang].filter(option => option[0] == verbosity)[0][1];

        const item = calculate("CHAPTER-TEXT", chapterCount, costing.chapterTextBase, costing.chapterTextLevel, verbosity);
        items.push(item);
        AppendInvoiceItem(itemsContainer, `${itemName} (${verboseLabel})`, item.unitQuantity, item.unitCost, item.total);
    }

    if (getLocalStorageItem(dataBookPrefix2 + 'chkAudioBook', false) == 'true') {

        let itemName = translationsbd['invoiceChapterAudio'][lang];
        let verboseLabel = translationsbd['selectVerbosity'].options[lang].filter(option => option[0] == verbosity)[0][1];

        const item = calculate("CHAPTER-AUDIO", chapterCount, costing.chapterAudioBase, costing.chapterAudioLevel, verbosity);
        items.push(item);
        AppendInvoiceItem(itemsContainer, `${itemName} (${verboseLabel})`, item.unitQuantity, item.unitCost, item.total);
    }

    if (getLocalStorageItem(dataBookPrefix1 + 'chkChapterImages', false) == 'true') {
        let itemName = translationsbd['invoiceChapterImages'][lang];
        const item = calculate("CHAPTER-IMAGE", chapterCount, costing.chapterImage);
        items.push(item);
        AppendInvoiceItem(itemsContainer, itemName, item.unitQuantity, item.unitCost, item.total);
    }


    const calculatedTotal = items.reduce((accumulator, item) => accumulator + item.total, 0);
    const total = calculateChargedCost(calculatedTotal);

    appendInvoiceTotal(container, total, 'chkBookGenInvoiceAccept',
        descriptionId = null,
        warningId = 'invoiceWarning');

    invoicePresentedItems = items;
    invoicePresentedCost = total;

    return container;
}


// ----------------------------------------------
// Calculate the item cost
// ----------------------------------------------
function calculate(itemNameId, unitQuantity, unitCost, unitCostVerbosity = 0, verbosityLevel = 0) {

    if (unitCostVerbosity == null) unitCostVerbosity = 0;
    if (verbosityLevel == null) verbosityLevel = 0;

    const total = unitQuantity * (unitCost + (unitCostVerbosity * (verbosityLevel - 1)));

    let totalRounded = total.toFixed(2);
    let totalRoundedNumber = parseFloat(totalRounded);

    var item = {
        name: itemNameId,
        unitQuantity: unitQuantity,
        unitCost: unitCost,
        unitCostVerbosity: unitCostVerbosity,
        VerbosityLevel: verbosityLevel,
        total: totalRoundedNumber
    }

    return item;
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validGenBookInvoiceData() {

    const accept = document.getElementById('chkBookGenInvoiceAccept');

    if (!accept.checked) {
        let error = translationsbd['invoiceNotAccepted'][lang];
        markMissingCheckes([accept], error);
        return false;
    }

    return true;
}


// ----------------------------------------------
// Append the total invoice cost to the view
// ----------------------------------------------
function appendInvoiceTotal(container, cost, checkboxId, descriptionId = null, warningId = null) {

    const userInput = document.createElement('div');
    userInput.classList.add('user-input');
    container.appendChild(userInput);

    label = document.createElement('div');
    label.classList.add('label');
    label.style.marginTop = '15px';
    label.innerText = translationsbd['invoiceTotal'][lang];
    userInput.appendChild(label);

    if (descriptionId != null) {
        const description = document.createElement('div');
        description.classList.add('description');
        description.innerText = translationsbd[descriptionId][lang];
        userInput.appendChild(description);
    }

    const total = document.createElement('div');
    total.classList.add('invoice-total-container');
    total.style.maxWidth = '350px';
    userInput.appendChild(total);

    const checkbox = document.createElement('div');
    checkbox.classList.add('invoice-total');
    checkbox.classList.add('user-checkbox');
    checkbox.style.alignItems = 'center';
    total.appendChild(checkbox);

    const input = document.createElement('input');
    input.type = 'checkbox';
    input.id = checkboxId;
    input.name = checkboxId;
    checkbox.appendChild(input);

    label = document.createElement('label');
    label.htmlFor = checkboxId;
    label.innerText = translationsbd['invoiceAccept'][lang];
    checkbox.appendChild(label);

    const totalCost = document.createElement('div');
    totalCost.classList.add('total');
    totalCost.innerText = cost.toFixed(0);
    checkbox.appendChild(totalCost);

    const coin = document.createElement('img');
    coin.src = 'images/intellinium-black-64p-icon.png';
    coin.width = 32;
    coin.height = 32;
    checkbox.appendChild(coin);

    if (warningId != null) {
        const warning = document.createElement('div');
        warning.classList.add('warning');
        warning.innerText = translationsbd[warningId][lang];
        total.appendChild(warning);
    }

    const error = document.createElement('div');
    error.classList.add('error-input-message');
    error.id = `${checkboxId}-error`;
    error.style.marginTop = '-5px';
    error.style.maxWidth = '359px';
    container.appendChild(error);


    // Confirm if the user has enough credit to continue
    if (cost > profile.finance.credits) {
        const balanceError = container.querySelector('[id="account-balance-error"]');
        balanceError.style.display = 'block';
        balanceError.innerText = translationsbd['invoiceInsuficientCredits'][lang];

        input.disabled = true;
        input.style.backgroundColor = '#eee';
    }
}


// ----------------------------------------------
// Append an item (a row) to the items list
// ----------------------------------------------
function AppendInvoiceItem(items, name, quantity, price, total) {

    function append(container, className, text) {

        const div = document.createElement('div');
        div.classList.add(className);
        div.innerText = text;
        container.appendChild(div);
    }

    const row = document.createElement('div');
    row.classList.add('invoice-item');
    items.appendChild(row);

    const left = document.createElement('div');
    left.classList.add('left');
    row.appendChild(left);

    const right = document.createElement('div');
    right.classList.add('right');
    row.appendChild(right);

    append(left, 'name', name);
    append(right, 'quantity', `${quantity}x`);
    append(right, 'price', price.toFixed(2));
    append(right, 'total', total.toFixed(2));
}


// ----------------------------------------------
// Create the main structure of the invoice view
// ----------------------------------------------
function createInvoiceBody(viewTitleId, descriptionId) {

    const width = '350px';

    const container = createUserInputsView(viewTitleId);
    container.classList.add('user-input');

    const helper = document.createElement('div');
    helper.classList.add('view-description');
    helper.innerText = translationsbd[descriptionId][lang];
    container.appendChild(helper);


    // Remaining coins for the current user
    const accountLabel = document.createElement('div');
    accountLabel.classList.add('label');
    accountLabel.innerText = translationsbd['invoiceMyAccount'][lang];
    container.appendChild(accountLabel);

    const accountBalance = document.createElement('div');
    accountBalance.id = 'account-balance';
    accountBalance.classList.add('invoice-items');
    accountBalance.style.display = 'flex';
    accountBalance.style.flexDirection = 'row';
    accountBalance.style.alignItems = 'center';
    accountBalance.style.maxWidth = width;
    accountBalance.style.flexWrap = 'nowrap';
    container.appendChild(accountBalance);

    const accountText1 = document.createElement('div');
    accountText1.innerText = translationsbd['invoiceIOwn'][lang];
    accountBalance.appendChild(accountText1);

    const coin = document.createElement('img');
    coin.src = 'images/intellinium-black-64p-icon.png';
    coin.style.marginLeft = '3px';
    coin.width = 18;
    coin.height = 18;
    accountBalance.appendChild(coin);

    const accountText2 = document.createElement('div');
    accountText2.style.paddingLeft = '3px';
    accountText2.style.paddingRight = '3px';
    accountText2.style.fontWeight = 'bold';
    accountText2.innerText = profile.finance.credits;
    accountBalance.appendChild(accountText2);

    const accountText3 = document.createElement('div');
    accountText3.innerText = translationsbd['intellinium'][lang] + (profile.finance.credits > 1 ? 's' : '');
    accountBalance.appendChild(accountText3);

    const error = document.createElement('div');
    error.id = 'account-balance-error';
    error.classList.add('error-input-message');
    error.style.maxWidth = '359px';
    container.appendChild(error);


    // Invoice details
    var label = document.createElement('div');
    label.classList.add('label');
    label.style.marginTop = '15px';
    label.innerText = translationsbd['invoiceComponents'][lang];
    container.appendChild(label);

    const items = document.createElement('div');
    items.classList.add('invoice-items');
    items.style.maxWidth = width;
    container.appendChild(items);

    return [container, items];
}
