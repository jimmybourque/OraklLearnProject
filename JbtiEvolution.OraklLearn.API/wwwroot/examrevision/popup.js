// ----------------------------------------------------------
// Shows the popup windows
// ----------------------------------------------------------
function showGenericModal(promise, title, text) {

    document.getElementById('genericModalTitle').innerText = title;
    document.getElementById('genericModalText').innerText = text;

    const buttonContainer = document.getElementById('genericModalButton');
    buttonContainer.innerHTML = '';

    const cancelBtn = document.createElement('button');
    cancelBtn.innerText = translationel['userCancel'][lang];;
    cancelBtn.style.marginRight = '5px';
    cancelBtn.addEventListener('click', (e) => {

        e.stopPropagation();
        closeGenericModal();
    });
    buttonContainer.appendChild(cancelBtn);

    const confirmBtn = document.createElement('button');
    confirmBtn.innerText = translationel['userConfirm'][lang];
    confirmBtn.addEventListener('click', (e) => {

        e.stopPropagation();
        promise();
        closeGenericModal();
    });
    buttonContainer.appendChild(confirmBtn);

    document.getElementById('genericModal').style.display = 'block';
}


// ----------------------------------------------------------
// Closes the popup windows
// ----------------------------------------------------------
function closeGenericModal() {

    document.getElementById('genericModal').style.display = 'none';
}