// ----------------------------------------------------------
// Generates the view to select an existing book structure 
// with the objective of creating a deeper book.
// ----------------------------------------------------------
function renderBookRefDeeperBook() {

    return renderBookReference(true);
}


// ----------------------------------------------------------
// Generates the view to notify the user about the possibility 
// of a bad result when generating a deeper book.
// ----------------------------------------------------------
function renderBookDeeperWarning() {

    let imageFile = 'warning.png';
        
    container = createUserInputsView('deeperBookDevCaptionWarning');
    container.id = 'book-deeper-warning';
    container.classList.add('user-input');

    const row = document.createElement('div');
    row.style.display = 'flex';
    row.style.flexDirection = 'row';
    row.style.gap = '5px';
    row.style.paddingTop = '20px';
    row.style.paddingBottom = '10px';
    row.style.backgroundColor = 'white';
    row.style.borderRadius = '20px';
    row.style.maxWidth = '500px';

    if (viewStyle == 'style1') {
        row.style.border = `1px solid ${style1Border}`;
    } else if (viewStyle == 'style2') {
        row.style.border = `1px solid ${style2Border}`;
    } else if (viewStyle == 'style3') {
        row.style.border = `1px solid ${style3Border}`;
    }

    container.appendChild(row);

    const img = document.createElement('img');
    img.src = `images/${imageFile}`;
    img.style.width = '100px';
    img.style.height = '100px';
    img.style.opacity = '0.8';
    img.style.marginBottom = '30px';
    img.style.marginLeft = '5px';
    row.appendChild(img);

    const contentContainer = document.createElement('div');
    row.appendChild(contentContainer);

    const description = document.createElement('div');
    description.innerText = translationsbd['deeperBookDevTextWarning'][lang];
    description.style.fontSize = '18px';
    description.style.fontFamily = '"Palatino Linotype", Palatino, Georgia, "Times New Roman", serif';
    description.style.maxWidth = '400px';
    description.style.textAlign = 'center';
    description.style.marginRight = '10px';
    description.style.marginBottom = '10px';
    description.style.color = 'black';
    contentContainer.appendChild(description);


    // User confirmation
    const checkboxId = 'chkDeeperBookiWarningConfirmed';

    const userInput = document.createElement('div');
    userInput.classList.add('user-input');
    contentContainer.appendChild(userInput);

    const checkbox = document.createElement('div');
    checkbox.classList.add('user-checkbox');
    userInput.appendChild(checkbox);

    const input = document.createElement('input');
    input.type = 'checkbox';
    input.id = checkboxId;
    input.name = checkboxId;
    input.checked = getLocalStorageItem(dataBookDeeperPrefix + 'chkDeeperBookiWarningConfirmed', 'false') == 'true';
    checkbox.appendChild(input);

    label = document.createElement('label');
    label.htmlFor = checkboxId;
    label.innerText = translationsbd['understood'][lang];
    checkbox.appendChild(label);

    const error = document.createElement('div');
    error.classList.add('error-input-message');
    error.id = `${checkboxId}-error`;
    error.style.marginTop = '-5px';
    error.style.maxWidth = '359px';
    contentContainer.appendChild(error);


    return container;
}


// ----------------------------------------------
// Be sure the user understands the warning.
// ----------------------------------------------
function validBookDeeperWarning() {

    const confirmed = document.getElementById('chkDeeperBookiWarningConfirmed');

    if (!confirmed.checked) {
        let error = translationsbd['deeperBookMissingWarnConfirmation'][lang];
        markMissingCheckes([confirmed], error);
        localStorage.setItem(dataBookDeeperPrefix + 'chkDeeperBookiWarningConfirmed', 'false');
        return false;
    }

    localStorage.setItem(dataBookDeeperPrefix + 'chkDeeperBookiWarningConfirmed', 'true');
    return true;
}


// ----------------------------------------------------------
// Invoke the API to get and display the book collection in the UI
// ----------------------------------------------------------
async function displayBookCollection(onSelection) {

    bookList = document.getElementById('popupBookListView');
    bookList.innerHTML = '';
    setUserInputsView(bookList, 'viewBookCollection', false);

    const failure = async (response) => {

        let error = translationsbd['networkingError'][lang];
        alert(error);
    };


    if (await getBookCollection(failure)) {

        function normalizeString(str) {
            return str.normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase();
        }

        const collectionContainer = document.createElement('div');
        collectionContainer.style.height = '465px';
        collectionContainer.classList.add('collection-Container');

        const collectionItem = document.createElement('div');


        // Add search bar
        const searchLabel = document.createElement('div');
        searchLabel.innerText = translationsbd['filter'][lang];
        collectionContainer.appendChild(searchLabel);

        const search = document.createElement('input');
        search.classList.add('collection-search-bar');
        search.id = 'collection-search-right';
        search.style.boxShadow = '3px 3px 5px 1px rgba(0, 0, 0, 0.5)';
        search.style.border = '2px solid gray';
        search.style.marginBottom = '20px';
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
        collectionScrollable.style.flexGrow = 1;
        collectionContainer.appendChild(collectionScrollable);

        collectionScrollable.appendChild(collectionItem);

        collection.items.forEach(item => {

            const rowContainer = document.createElement('div');
            rowContainer.style.backgroundColor = 'rgba(0, 64, 133, 0.06)';
            rowContainer.style.marginBottom = '5px';
            rowContainer.style.marginRight = '2px';
            rowContainer.style.cursor = 'pointer';
            rowContainer.style.padding = '5px';
            rowContainer.style.border = '1px dotted rgb(102, 102, 102)';
            rowContainer.style.borderRadius = '5px';

            rowContainer.classList.add('collection-item-holder');
            rowContainer.style.marginBottom = '10px';
            rowContainer.style.cursor = 'pointer';
            rowContainer.addEventListener('click', () => {

                document.getElementById('txtBid').value = item.bid;
                document.getElementById('popupBookList').style.display = 'none';
                onSelection();
            });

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

        bookList.appendChild(collectionContainer);


        // Close button
        const btnCancel = document.createElement('button');
        btnCancel.innerText = translationsbd['cancelMenu'][lang];
        btnCancel.style.width = '100%';
        btnCancel.style.marginTop = '20px';
        btnCancel.addEventListener('click', (e) => {
            e.stopPropagation();
            document.getElementById('popupBookList').style.display = 'none';
        })
        bookList.appendChild(btnCancel);

        document.getElementById('popupBookList').style.display = 'flex';
    }
}


// ----------------------------------------------------------
// Validates that the book has been loaded and the structure 
// part has been selected.
// ----------------------------------------------------------
function validBookRefDeeperBookData() {

    const bidText = document.getElementById('txtBid');

    if (!isValidGUID(bidText.value)) {
        markInputInvalid([bidText], translationsbd['mustFillValidBid'][lang]);
        return; // Load a book before applying the next 
    }

    if (document.getElementById('deepBookTitle').innerText == '') {
        markInputInvalid([bidText], translationsbd['mustLoadBookStructure'][lang]);
        return; // Load a book before applying the next 
    }

    markInputValid([bidText]);

    // Fragment selection
    var fragment = document.getElementById('selDeepFragment');
    if (fragment.selectedIndex < 0) {
        markInputInvalid([fragment], translationsbd['mustSelectBookFragment'][lang]);
        return;
    }

    const fragmentId = fragment.options[fragment.selectedIndex].value;
    if (fragmentId == null || fragmentId == '')
        markInputInvalid([fragment], translationsbd['mustSelectBookFragment'][lang]);

    return true;
}


// ----------------------------------------------------------
// Saves the user's selection for a deeper book process.
// ----------------------------------------------------------
function saveBookRefDeeperBookData() {

    localStorage.setItem(dataBookRefPrefix + 'txtBid', document.getElementById('txtBid').value);

    var fragment = document.getElementById('selDeepFragment');

    if (fragment.selectedIndex != -1) {

        const fragmentId = fragment.options[fragment.selectedIndex].value;
        localStorage.setItem(dataBookRefPrefix + 'selDeepFragment', fragmentId);

        // This text will be used to replace the subject and keywords of the generated book 
        // after the user will confirmed the generation process.
        existingBookFragment = fragment.options[fragment.selectedIndex].text;        
    }
}


// ----------------------------------------------------------
// Generates the view to select an existing book structure 
// with the objective of creating an exam.
// ----------------------------------------------------------
function renderBookRefExam() {

    return renderBookReference(false);
}


// ----------------------------------------------------------
// Validates that the book has been loaded
// ----------------------------------------------------------
function validBookRefExamData() {

    const bidText = document.getElementById('txtBid');

    if (!isValidGUID(bidText.value)) {
        markInputInvalid([bidText], translationsbd['mustFillValidBid'][lang]);
        return; // Load a book before applying the next 
    }

    if (document.getElementById('deepBookTitle').innerText == '') {
        markInputInvalid([bidText], translationsbd['mustLoadBookStructure'][lang]);
        return; // Load a book before applying the next 
    }

    markInputValid([bidText]);
    return true;
}


// ----------------------------------------------------------
// Saves the user's selection for an exam generator process.
// ----------------------------------------------------------
function saveBookRefExamData() {

    localStorage.setItem(dataBookRefPrefix + 'txtBid', document.getElementById('txtBid').value);
}


// ----------------------------------------------------------
// Create the view to fill the book reference and the fragment 
// to generate the book.
// ----------------------------------------------------------
function renderBookReference(selectFragment) {

    const container = createUserInputsView('viewBookReferenceOptions');

    const bid = createInputText('txtBid', 'textboxBid', maxWidth = '315px', maxLength = 36, isZone = false);

    const bidText = bid.querySelector('input[type="text"]');
    bidText.placeholder = '00000000-0000-0000-0000-000000000000';
    bidText.style.minWidth = '315px';
    bidText.style.maxWidth = '315px';
    container.appendChild(bid);


    const buttonsContainer = document.createElement('div');
    buttonsContainer.style.backgroundColor = 'white';
    buttonsContainer.style.borderRadius = '10px';
    buttonsContainer.style.marginTop = '5px';
    buttonsContainer.style.marginBottom = '20px';
    buttonsContainer.style.minWidth = '295px';
    buttonsContainer.style.maxWidth = '295px';
    buttonsContainer.style.padding = '10px';
    container.appendChild(buttonsContainer);

    // Load with the BID
    const lblLoadFromBid = document.createElement('div');
    lblLoadFromBid.classList.add('label');
    lblLoadFromBid.style.fontSize = '14px';
    lblLoadFromBid.style.fontWeight = 'bold';
    lblLoadFromBid.style.color = '#444';
    lblLoadFromBid.innerText = translationsbd['loadFromBidLabel'][lang];
    buttonsContainer.appendChild(lblLoadFromBid);

    const btnLoadFromBid = document.createElement('button');
    btnLoadFromBid.style.width = '100%';
    btnLoadFromBid.style.marginTop = '5px';
    btnLoadFromBid.style.maxWidth = bidText.style.maxWidth;
    btnLoadFromBid.innerText = translationsbd['loadFromBidButton'][lang];
    buttonsContainer.appendChild(btnLoadFromBid);


    // Load form the collection
    const lblSelect = document.createElement('div');
    lblSelect.classList.add('label');
    lblSelect.style.marginTop = '15px';
    lblSelect.style.fontSize = '14px';
    lblSelect.style.fontWeight = 'bold';
    lblSelect.style.color = '#444';
    lblSelect.innerText = translationsbd['bookSelectLabel'][lang];
    buttonsContainer.appendChild(lblSelect);

    const btnSelect = document.createElement('button');
    btnSelect.style.width = '100%';
    btnSelect.style.marginTop = '5px';
    btnSelect.style.maxWidth = bidText.style.maxWidth;
    btnSelect.innerText = translationsbd['bookSelectButton'][lang];
    buttonsContainer.appendChild(btnSelect);


    const disabledButtons = () => {

        btnLoadFromBid.disabled = true;
        btnSelect.disabled = true;
    };

    const enabledButtons = () => {

        btnLoadFromBid.disabled = false;
        btnSelect.disabled = false;
    };

    btnLoadFromBid.addEventListener('click', async (e) => {

        e.stopPropagation();
        disabledButtons();

        // Get and clear the list
        if (selectFragment) {
            var selector = document.getElementById('selDeepFragment');
            while (selector.options.length > 0) selector.remove(0);
        }

        processBookStructure(bidText, selector, selectFragment);
        enabledButtons();
    });

    btnSelect.addEventListener('click', async (e) => {

        e.stopPropagation();
        disabledButtons();

        // Get and clear the list
        if (selectFragment) {
            var selector = document.getElementById('selDeepFragment');
            while (selector.options.length > 0) selector.remove(0);
        }

        const onSelection = async () => processBookStructure(bidText, selector, selectFragment);
        displayBookCollection(onSelection);

        enabledButtons();
    });


    container.appendChild(createReadOnlyText('deepBookTitle', 'deepBookTitle', maxWidth = '600px', isZone = true));

    if (selectFragment)
        container.appendChild(createInputSelect('selDeepFragment', 'selectDeepFragment', maxWidth = '610px', isZone = true));

    container.querySelector('[id="txtBid"]').value = getLocalStorageItem(dataBookRefPrefix + 'txtBid', '');

    return container;
}


// ----------------------------------------------------------
// Helper function that loads the book structure
// ----------------------------------------------------------
async function processBookStructure(bidText, selector, selectFragment) {

    document.getElementById('deepBookTitle').innerText = '';

    if (!isValidGUID(bidText.value)) {
        markInputInvalid([bidText], translationsbd['invalidBidValue'][lang]);
        return;
    }

    markInputValid([bidText]);

    const okPromise = async (jsonResponse) => {

        var response = await jsonResponse.json();
        existingBookStructure = response.structure;

        saveBookTopicFromObject(response.settings);
        saveBookSettingsFromObject(response.settings);
        saveChapterSettingsFromObject(response.settings);
        saveBookAudioSettingsFromObject(response.settings);
        saveBookContextSettingsFromObject(response.settings);

        document.getElementById('deepBookTitle').innerText = existingBookStructure.title;

        if (selectFragment) {

            let sectioni = 0;
            let chapteri = 0;

            existingBookStructure.sections.forEach((sectionItem, sectionIndex) => {

                if (sectionIndex !== 0 && sectionIndex !== existingBookStructure.sections.length - 1) {

                    sectioni++;

                    const newSection = document.createElement('option');
                    newSection.text = sectionItem.title;
                    newSection.value = `S${sectioni}`;
                    selector.add(newSection);

                    sectionItem.chapters.forEach((chapterItem) => {

                        chapteri++;

                        const newChapter = document.createElement('option');
                        newChapter.text = `>> ${chapterItem.title}`;
                        newChapter.value = `S${sectionIndex + 1}C${chapteri}`;
                        selector.add(newChapter);
                    });
                }
            });
        }
    };

    const failurePromise = async (jsonResponse) => {
 
        if (jsonResponse.status == 404)
            markInputInvalid([bidText], translationsbd['bookNotFound'][lang]);
        else
            markInputInvalid([bidText], `HTTP/${jsonResponse.status}`);
    };

    await getBookStructure(bidText.value, okPromise, failurePromise);
}
