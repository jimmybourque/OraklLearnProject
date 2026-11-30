// ----------------------------------------------------------
// Load data after all files are loaded
// ----------------------------------------------------------
window.addEventListener("load", function () {

    (async () => {

        switchLanguage();
        buildTopMenu('bookreader');

        document.getElementById('welcomeMessageLeftMenu').innerText = translationsbr['welcomeMessageLeftMenu'][lang];
        document.getElementById('welcomeMessage1').innerText = translationsbr['welcomeMessage1'][lang];
        document.getElementById('welcomeMessage2').innerText = translationsbr['welcomeMessage2'][lang];
        document.getElementById('btnCloseWindows').innerText = translationsbr['backToExam'][lang];

        const button = document.getElementById('btnShowCollection');
        button.innerText = translationsbr['showCollection'][lang];

        button.style.display = 'block';

        await loadUserProfile();
        await renderCollection();

        const params = new URLSearchParams(window.location.search);
        const bid = params.get("bid");
        const chapter = params.get("chp");

        if (bid) {
            await renderBook(bid, chapter);
        }
    })();
});


document.addEventListener('keydown', function (event) {

    if (event.key === 'Escape') {
        hideLeftMenu(event);
        hideRightMenu(event);
    }
});


// ----------------------------------------------------------
// Display the user's book collection.
// ----------------------------------------------------------
async function renderCollection() {

    if (!await loadCollection()) {
        alert('loadCollection failed')
        return;
    }

    function normalizeString(str) {
        return str.normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase();
    }

    const collectionContainer = document.createElement('div');
    collectionContainer.classList.add('collection-Container');

    const header = document.createElement('div');
    header.innerText = translationsbr['yourCollection'][lang];
    header.style.marginBottom = '20px';
    header.style.fontSize = '22px';
    header.classList.add('text');
    header.style.flexShrink = 0;
    collectionContainer.appendChild(header);

    const collectionItem = document.createElement('div');

    // Add search bar
    const searchLabel = document.createElement('div');
    searchLabel.classList.add('collection-search-header');
    searchLabel.innerText = translationsbr['filter'][lang];
    searchLabel.classList.add('text');
    collectionContainer.appendChild(searchLabel);

    const search = document.createElement('input');
    search.classList.add('collection-search-bar');
    search.id = 'collection-search-right';
    search.type = 'text';
    search.autocomplete = 'off';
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
    collectionScrollable.classList.add('right-main-menu-vertical-scroll');
    collectionScrollable.style.overflow = 'scroll';
    collectionScrollable.style.flexGrow = 1;
    collectionContainer.appendChild(collectionScrollable);

    collectionScrollable.style.marginBottom = '40px';
    collectionScrollable.appendChild(collectionItem);

    collection.items.forEach(item => {

        const rowContainer = document.createElement('div');
        rowContainer.classList.add('collection-item-holder');
        rowContainer.style.marginBottom = '5px';
        rowContainer.style.marginRight = '2px';
        rowContainer.style.cursor = 'pointer';
        rowContainer.style.padding = '5px';
        rowContainer.style.background = 'rgba(0, 64, 133, 0.06)';
        rowContainer.style.border = '1px dotted rgb(102, 102, 102)';
        rowContainer.style.borderRadius = '5px';
        rowContainer.addEventListener('click', () => renderBook(item.bid));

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


    if (collection.items.length == 0) {

        const emptyContainer = document.createElement('div');
        collectionItem.appendChild(emptyContainer);

        let text = translationsbr['generateBookAction'][lang];
        appendCircledModuleLink(emptyContainer, '/generator.html?p=bookgen', 'images/menu/book-generator.png', text, '80%');
    }


    const menu = document.getElementById('right-main-menu');
    menu.innerHTML = '';
    menu.appendChild(collectionContainer);
}


// ----------------------------------------------------------
// Display the user's book content.
// ----------------------------------------------------------
async function renderBook(bid, chapter) {

    if (!await loadBook(bid)) {
        showBookReaderMessage(
            translationsbr['bookUnavailableTitle'][lang],
            translationsbr['bookUnavailableMessage'][lang]);
        return;
    }

    // Clear initial visual
    const container = document.getElementById('book-container');
    container.innerHTML = '';

    if (document.body.classList.contains('welcome'))
        document.body.classList.remove('welcome');


    // Load the new content...
    addBookSummary(container);

    container.appendChild(addLegalNotice());

    const mainDiv = document.getElementById('left-main-menu');
    mainDiv.innerHTML = '';

    if (book.audioUrl != null)
        mainDiv.appendChild(addAudioBook(book.audioUrl));

    mainDiv.appendChild(createTableOfContent());

    container.appendChild(createContents());

    initializeAudio();
    initializeAudioSynchronization();
    initializeQuestionEvents();
    initializeHints();
    initializeAcronyms();
    setHintPositions();

    if (chapter) {
        document.getElementById(`chapter${chapter}`).scrollIntoView();
        document.getElementById('btnCloseWindows').style.display = 'block';
    } else {
        window.scrollTo({ top: 0, behavior: 'smooth' });
    }
}


// ----------------------------------------------------------
// Display a modal message in the book reader.
// ----------------------------------------------------------
function showBookReaderMessage(title, text) {

    let message = document.getElementById('bookReaderMessage');
    if (!message) {
        message = document.createElement('div');
        message.id = 'bookReaderMessage';
        message.classList.add('bookreader-message-background');

        const modal = document.createElement('div');
        modal.classList.add('bookreader-message-modal');
        message.appendChild(modal);

        const titleElement = document.createElement('div');
        titleElement.id = 'bookReaderMessageTitle';
        titleElement.classList.add('bookreader-message-title');
        modal.appendChild(titleElement);

        const textElement = document.createElement('div');
        textElement.id = 'bookReaderMessageText';
        textElement.classList.add('bookreader-message-text');
        modal.appendChild(textElement);

        const buttonContainer = document.createElement('div');
        buttonContainer.classList.add('bookreader-message-buttons');
        modal.appendChild(buttonContainer);

        const okButton = document.createElement('button');
        okButton.type = 'button';
        okButton.innerText = translationsbr['okButton'][lang];
        okButton.addEventListener('click', (e) => {
            e.stopPropagation();
            closeBookReaderMessage();
        });
        buttonContainer.appendChild(okButton);

        message.addEventListener('click', closeBookReaderMessage);
        modal.addEventListener('click', (e) => e.stopPropagation());
        document.body.appendChild(message);
    }

    document.getElementById('bookReaderMessageTitle').innerText = title;
    document.getElementById('bookReaderMessageText').innerText = text;
    message.style.display = 'flex';
}


// ----------------------------------------------------------
// Close the modal message in the book reader.
// ----------------------------------------------------------
function closeBookReaderMessage() {

    const message = document.getElementById('bookReaderMessage');
    if (message) {
        message.style.display = 'none';
    }
}
