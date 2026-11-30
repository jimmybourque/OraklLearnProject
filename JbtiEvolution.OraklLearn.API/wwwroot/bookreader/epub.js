// Download the EPUB book from the user's collection.
async function downloadEpubBook(bid) {
    const url = await getEpubBookUrl(bid);
    if (url)
        window.open(url, '_blank');
}

// Display the EPUB actions confirmation window.
function showEpubActions(bid) {
    let message = document.getElementById('epubActionsMessage');
    if (!message) {
        message = document.createElement('div');
        message.id = 'epubActionsMessage';
        message.classList.add('bookreader-message-background');

        const modal = document.createElement('div');
        modal.classList.add('bookreader-message-modal');
        message.appendChild(modal);

        const title = document.createElement('div');
        title.classList.add('bookreader-message-title');
        modal.appendChild(title);

        const text = document.createElement('div');
        text.classList.add('bookreader-message-text');
        text.style.whiteSpace = 'pre-line';
        modal.appendChild(text);

        const buttons = document.createElement('div');
        buttons.classList.add('bookreader-message-buttons');
        modal.appendChild(buttons);

        const cancel = document.createElement('button');
        cancel.type = 'button';
        cancel.classList.add('epub-actions-cancel');
        cancel.addEventListener('click', closeEpubActions);
        buttons.appendChild(cancel);

        const copy = document.createElement('button');
        copy.type = 'button';
        copy.classList.add('epub-actions-copy');
        buttons.appendChild(copy);

        const download = document.createElement('button');
        download.type = 'button';
        download.classList.add('epub-actions-download');
        buttons.appendChild(download);

        message.addEventListener('click', closeEpubActions);
        modal.addEventListener('click', (event) => event.stopPropagation());
        document.body.appendChild(message);
    }

    const [title, text, cancel, copy, download] = [
        message.querySelector('.bookreader-message-title'),
        message.querySelector('.bookreader-message-text'),
        message.querySelector('.bookreader-message-buttons button:nth-child(1)'),
        message.querySelector('.bookreader-message-buttons button:nth-child(2)'),
        message.querySelector('.bookreader-message-buttons button:nth-child(3)')
    ];

    title.innerText = translationsbr['EpubActionsTitle'][lang];
    text.innerText = `${translationsbr['EpubActionsText'][lang]}\n\n${translationsbr['EpubActionsHint'][lang]}`;
    cancel.innerText = translationsbr['EpubCancel'][lang];
    copy.innerText = translationsbr['CopyEpubUrl'][lang];
    download.innerText = translationsbr['EpubDownload'][lang];
    copy.onclick = () => copyEpubBookUrl(bid, copy);
    download.onclick = async () => {
        closeEpubActions();
        await downloadEpubBook(bid);
    };
    message.style.display = 'flex';
}

function closeEpubActions() {
    const message = document.getElementById('epubActionsMessage');
    if (message)
        message.style.display = 'none';
}

// Copy a fresh signed EPUB URL to the clipboard.
async function copyEpubBookUrl(bid, button) {
    const url = await getEpubBookUrl(bid);
    if (!url)
        return false;

    try {
        if (navigator.clipboard?.writeText)
            await navigator.clipboard.writeText(url);
        else {
            const input = document.createElement('textarea');
            input.value = url;
            input.style.position = 'fixed';
            input.style.opacity = '0';
            document.body.appendChild(input);
            input.select();
            document.execCommand('copy');
            input.remove();
        }

        const originalText = button.innerText;
        const originalBackgroundColor = button.style.backgroundColor;
        const originalColor = button.style.color;
        button.innerText = translationsbr['EpubUrlCopied'][lang];
        button.style.backgroundColor = '#2e7d32';
        button.style.color = '#ffffff';
        setTimeout(() => {
            button.innerText = originalText;
            button.style.backgroundColor = originalBackgroundColor;
            button.style.color = originalColor;
            closeEpubActions();
        }, 1500);
        return true;
    }
    catch (error) {
        console.warn(error);
        return false;
    }
}
