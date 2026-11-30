function renderWelcomeBookGenerator() {

    return renderWelcome('pipelineBookGenerator', 'book-generator.png', 'welcomeViewBookGenDesc', true);
}


function renderWelcomeBookMedia() {

    return renderWelcome('pipelineBookMedia', 'book-media.png', 'welcomeViewBookMediaDesc', false);
}


function resetBookGenDefaults() {

    if (document.getElementById('chkResetDefaults').checked) {

        clearLocalStorageItems(dataBookRefPrefix);
        clearLocalStorageItems(dataPrefixTopic);
        clearLocalStorageItems(dataBookPrefix1);
        clearLocalStorageItems(dataBookPrefix2);

        console.log('Default values are reset with the user profile\'s default values');
    }

    return true;
}


function renderWelcomeBookDeeper() {

    return renderWelcome('pipelineBookDeeper', 'book-deeper.png', 'welcomeViewBookDeepDesc', false);
}


function renderWelcomeExamGenerator() {

    return renderWelcome('pipelineExamGenerator', 'exam-generator.png', 'welcomeViewExamGenDesc', true);
}

function resetExamGenDefaults() {

    console.log(document.getElementById('chkResetDefaults').checked);
    if (document.getElementById('chkResetDefaults').checked) {

        clearLocalStorageItems(dataBookRefPrefix);
        clearLocalStorageItems(dataExamSettingsPrefix);
        clearLocalStorageItems(dataExamQuestionPrefix);

        console.log('Default values are reset with the user profile\'s default values');
    }

    return true;
}


// --------------------------------------------------------
// Render the welcome view for a specific processing pipeline
// --------------------------------------------------------
function renderWelcome(headerId, imageFile, descriptionId, resetEnabled) {

    container = createUserInputsView(headerId);
    container.id = 'viewWelcome';
    container.classList.add('user-input');

    const account = document.createElement('div');
    container.appendChild(account);

    if (profile != null)
        appendWelcomeAccountBalance(account);
    else
        afterProfileObservers.push(() => appendWelcomeAccountBalance(account));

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


    let imageWidth = '200px';
    if (imageFile == 'book-generator.png') {
        imageWidth = '400px';
    } else if (imageFile == 'book-deeper.png') {
        imageWidth = '850px';
    } else if (imageFile == 'exam-generator.png') {
        imageWidth = '500px';
    } else if (imageFile == 'book-media.png') {
        imageWidth = '350px';
    }

    const img = document.createElement('span');

    const imageUrl = `images/menu/${imageFile}`;
    img.classList.add('flow-image-generator-mask');
    img.style.setProperty('--mask-color', '63 111 104');
    img.style.setProperty('--image-width', `${imageWidth}`);

    img.style.maskImage = `url("${imageUrl}")`;
    img.style.webkitMaskImage = `url("${imageUrl}")`;
    row.appendChild(img);

    const description = document.createElement('div');
    description.innerText = translationsbd[descriptionId][lang];
    description.style.fontSize = '18px';
    description.style.fontFamily = '"Palatino Linotype", Palatino, Georgia, "Times New Roman", serif';
    description.style.maxWidth = '400px';
    description.style.textAlign = 'center';
    description.style.marginRight = '10px';
    description.style.marginBottom = '10px';
    description.style.color = 'black';
    row.appendChild(description);


    // If the user checks the reset option, the default values will be 
    // restored with the profile's default values.
    if (resetEnabled == true) {

        const resetContainer = document.createElement('div');
        resetContainer.style.display = 'flex';
        resetContainer.style.flexDirection = 'row';
        resetContainer.style.alignItems = 'center';
        resetContainer.style.marginTop = '10px';
        container.appendChild(resetContainer);

        const chkReset = document.createElement('input');
        chkReset.type = 'checkbox';
        chkReset.id = 'chkResetDefaults';
        chkReset.name = chkReset.id;
        resetContainer.appendChild(chkReset);

        const lblReset = document.createElement('label');
        lblReset.style.marginLeft = '5px';
        lblReset.htmlFor = chkReset.name;
        lblReset.innerText = translationsbd['resetValues'][lang];
        resetContainer.appendChild(lblReset);
    }

    return container;
}


function appendWelcomeAccountBalance(container) {

    const accountBalance = document.createElement('div');
    accountBalance.id = 'account-balance';
    accountBalance.classList.add('no-select');
    accountBalance.style.display = 'flex';
    accountBalance.style.flexDirection = 'row';
    accountBalance.style.alignItems = 'center';
    accountBalance.style.fontSize = '16px';
    accountBalance.style.marginBottom = '10px';
    container.appendChild(accountBalance);

    const label = document.createElement('div');
    label.style.paddingLeft = '3px';
    label.innerText = translationsbd['youHave'][lang];
    label.style.color = 'black';
    accountBalance.appendChild(label);

    const coin = document.createElement('img');
    coin.src = 'images/intellinium-black-64p-icon.png';
    coin.style.marginLeft = '3px';
    coin.width = 32;
    coin.height = 32;
    accountBalance.appendChild(coin);

    const number = document.createElement('div');
    number.style.paddingLeft = '3px';
    number.innerText = profile.finance.credits;
    number.style.color = 'black';
    number.style.fontWeight = 'bold';
    accountBalance.appendChild(number);
}
