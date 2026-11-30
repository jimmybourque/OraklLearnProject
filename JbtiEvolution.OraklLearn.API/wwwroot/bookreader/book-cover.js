// ----------------------------------------------------------
// Adds the audiobook control at the top of the book.
// ----------------------------------------------------------
function addAudioBook(uri) {

    const container = document.createElement('div');
    container.classList.add('audio-control-enabled');
    container.style.marginTop = '20px';
    container.style.marginBottom = '20px';
    container.style.marginLeft = '5px';
    container.style.marginRight = '5px';

    const text = document.createElement('div');
    text.classList.add('text');
    text.style.fontSize = '22px';
    text.style.marginLeft = '5px';
    text.style.marginBottom = '20px';
    text.innerText = translationsbr['listenAudioBook'][lang];
    container.appendChild(text);

    const source = document.createElement('source');
    source.src = uri;
    source.type = 'audio/mpeg';

    const audio = document.createElement('audio');
    audio.id = 'audio-book-player';
    audio.classList.add('audio-book-width');
    audio.controls = true;
    audio.appendChild(source);
    audio.appendChild(document.createTextNode(translationsbr['audioNotSupported'][lang]));
    container.appendChild(audio);

    container.appendChild(document.createElement('p'));

    return container;
}


// ----------------------------------------------------------
// Creates the visual for the book header, including image, 
// summary, tags, reading time, etc.
// ----------------------------------------------------------
function addBookSummary(bookRootContainer) {

    addBookImage(bookRootContainer);
    addBookTitle(bookRootContainer);

    // Reading time
    const lineContainer = document.createElement('div');
    lineContainer.style.display = 'flex';
    lineContainer.style.alignItems = 'center';
    bookRootContainer.appendChild(lineContainer);

    addBookReadingTime(lineContainer);
    addBookZoomButtons(lineContainer);

    const downloadLine = document.createElement('div');
    downloadLine.style.display = 'flex';
    downloadLine.style.alignItems = 'center';
    downloadLine.style.marginTop = '10px';
    downloadLine.style.marginLeft = '0';

    const download = document.createElement('button');
    download.addEventListener('click', () => downloadPdfBook(book.bid));
    download.style.color = '#004085'
    download.style.cursor = 'pointer';
    download.style.marginLeft = '0';
    download.style.color = '#ffffff';
    download.style.fontWeight = 'bold';
    download.innerText = translationsbr['PdfBook'][lang];
    downloadLine.appendChild(download);

    const epubDownload = document.createElement('button');
    epubDownload.addEventListener('click', () => showEpubActions(book.bid));
    epubDownload.style.color = '#004085';
    epubDownload.style.cursor = 'pointer';
    epubDownload.style.marginLeft = '10px';
    epubDownload.style.color = '#ffffff';
    epubDownload.style.fontWeight = 'bold';
    epubDownload.innerText = translationsbr['EpubBook'][lang];
    downloadLine.appendChild(epubDownload);

    bookRootContainer.appendChild(document.createElement('p'));

    addBookTags(bookRootContainer);
    bookRootContainer.appendChild(document.createElement('p'));

    addBookSummaryText(bookRootContainer);
    bookRootContainer.appendChild(downloadLine);
    bookRootContainer.appendChild(document.createElement('p'));
}


// ----------------------------------------------------------
// Adds the summary of the book at the top of the page.
// ----------------------------------------------------------
function addBookSummaryText(bookRootContainer) {

    const container = document.createElement('div');
    container.classList.add('text');
    container.classList.add('resume');
    container.style.fontSize = '16px';
    container.style.color = 'black';
    const htmlContent = formatHtmlAcronyms(marked.parse(book.summary));
    appendSanitizedHtml(container, htmlContent);
    container.style.marginBottom = '20px';
    bookRootContainer.appendChild(container);
}


// ----------------------------------------------------------
// Adds the legal notice of no responsibility.
// ----------------------------------------------------------
function addLegalNotice() {

    const container = document.createElement('div');
    container.classList.add('clearfix', 'bookreader-legal-notice');
    container.style.marginTop = '20px';
    container.style.fontSize = '13px';
    container.style.marginBottom = '40px';
    container.style.color = 'gray';

    const noticeRow = document.createElement('div');
    noticeRow.classList.add('bookreader-notice-row');

    const branding = document.createElement('div');
    branding.classList.add('bookreader-branding');

    const jbtiLink = document.createElement('a');
    jbtiLink.href = 'https://www.linkedin.com/in/jimmybourque/';
    branding.appendChild(jbtiLink);

    const logo = document.createElement('img');
    logo.src = 'data:image/png;base64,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';
    logo.alt = 'OraklLearn';
    logo.src = '/images/orakllearn-logo.png';
    logo.classList.add('img-left');
    jbtiLink.appendChild(logo);

    noticeRow.appendChild(branding);

    // Format date time
    const created = new Date(book.created);
    const formattedDate = book.language == 'fr'
        ? created.toLocaleDateString('fr-CA', { month: 'long', year: 'numeric' })
        : created.toLocaleDateString('en-CA', { month: 'long', year: 'numeric' })


    const legalText = document.createElement('div');
    legalText.classList.add('text');
    legalText.innerText = (translationsbr['legalNotice'][book.language]).replace('{date}', formattedDate);
    noticeRow.appendChild(legalText);
    container.appendChild(noticeRow);

    const bid = String(book.bid || '');
    const bidRow = document.createElement('div');
    bidRow.classList.add('bookreader-bid');

    const bidText = document.createElement('span');
    bidText.textContent = `BID: ${bid}`;
    bidRow.appendChild(bidText);

    const copyButton = document.createElement('button');
    copyButton.type = 'button';
    copyButton.classList.add('bookreader-bid-copy');
    copyButton.title = 'Copier le BID';
    copyButton.setAttribute('aria-label', 'Copier le BID');
    const copyIcon = document.createElement('img');
    copyIcon.classList.add('bookreader-copy-icon');
    copyIcon.src = 'images/copy-clipboard.svg?v=3';
    copyIcon.alt = '';
    copyButton.appendChild(copyIcon);
    copyButton.addEventListener('click', async () => {
        try {
            if (navigator.clipboard?.writeText)
                await navigator.clipboard.writeText(bid);
            else {
                const input = document.createElement('textarea');
                input.value = bid;
                input.style.position = 'fixed';
                input.style.opacity = '0';
                document.body.appendChild(input);
                input.select();
                document.execCommand('copy');
                input.remove();
            }
        } catch (error) {
            console.error('Unable to copy the book BID.', error);
        }
    });
    bidRow.appendChild(copyButton);
    container.appendChild(bidRow);

    return container;
}
