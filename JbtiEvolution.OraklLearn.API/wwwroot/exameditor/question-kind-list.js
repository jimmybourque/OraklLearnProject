var questionKindItemFilterNormalUrl = '../images/icons8/id-3004-size-160-color-000000-de71aed5.png';
var questionKindItemFilterActiveUrl = '../images/icons8/id-3720-size-16-color-005cc1-65172105.png'


// --------------------------------------------------------------------------
// All supported question types along with their corresponding icons.
// --------------------------------------------------------------------------
var questionKindList = [
    {
        url: 'images/select-icon-{lang}.png',
        headerId: 'kindLabel_select',
        kind: 'select'
    },
    {
        url: 'images/choices-icon-{lang}.png',
        headerId: 'kindLabel_choices',
        kind: 'choices'
    },
    {
        url: 'images/yesno-icon-{lang}.png',
        headerId: 'kindLabel_yesno',
        kind: 'yesno'
    },
    {
        url: 'images/scrambled-icon.png',
        headerId: 'kindLabel_scrambled',
        kind: 'scrambled'
    },
    {
        url: 'images/textbox-icon-{lang}.png',
        headerId: 'kindLabel_text',
        kind: 'text'
    },
    {
        url: 'images/flow-icon-{lang}.png',
        headerId: 'kindLabel_flow',
        kind: 'flow'
    },
    {
        url: 'images/finderror-icon-{lang}.png',
        headerId: 'kindLabel_finderror',
        kind: 'finderror'
    },
    {
        url: 'images/intruder-icon-{lang}.png',
        headerId: 'kindLabel_intruder',
        kind: 'intruder'
    },
    {
        url: 'images/linelink-icon.png',
        headerId: 'kindLabel_linelink',
        kind: 'linelink'
    },
    {
        url: 'images/matrixcategory-icon-{lang}.png',
        headerId: 'kindLabel_matrixcategory',
        kind: 'matrixcategory'
    },
    {
        url: 'images/wordbox-icon-{lang}.png',
        headerId: 'kindLabel_wordbox',
        kind: 'wordbox'
    }
];


// --------------------------------------------------------------------------
// Filters all questions of the specified type provided as a parameter.
// --------------------------------------------------------------------------
function setQuestionKindFilterActive(kind) {

    const items = document.querySelectorAll('.questionItemOptionImg');

    items.forEach(item => {

        if (item.getAttribute('data-kind') == kind)
            item.src = questionKindItemFilterActiveUrl
        else if (item.src != questionKindItemFilterNormalUrl)
            item.src = questionKindItemFilterNormalUrl
    });
}


// --------------------------------------------------------------------------
// Populates the question-kind list and dynamically generates the UI elements 
// for each question kind. Adds functionality for filtering, adding, and 
// displaying the count of questions for each question type.
// --------------------------------------------------------------------------
function fillQuestionKindList() {

    console.log('Initialize question-kinds list');

    var container = document.getElementById('examQuestionKinds');

    // The question-kind list is embedded inside the right menu on mobile devices.
    // 
    if (getDeviceType() == 'Android' || getDeviceType() == 'iOS') {

        container.style.display = 'none';
        container.style.width = '0px';

        container = document.getElementById('menu-question-kind');
    } else {

        // On desktop, hide the right menu
        document.getElementById('right-main-menu').style.display = 'none';
        document.getElementById('right-main-menu-button').style.display = 'none';
    }

    container.innerHTML = '';

    questionKindList.forEach(item => {

        item.count = 0;

        let url = item.url.replace('{lang}', lang);

        const holder = document.createElement('div');
        holder.classList.add('questionItemHolder');


        const header = document.createElement('div');
        header.classList.add('questionKindHeader');
        header.innerText = translationse[item.headerId][lang];
        holder.appendChild(header);


        const glyph = document.createElement('img');
        glyph.src = url;
        holder.appendChild(glyph);


        const options = document.createElement('div');
        options.classList.add('questionItemOption');
        holder.appendChild(options);


        const filterOption = document.createElement('img');
        filterOption.classList.add('questionItemOption');
        filterOption.classList.add('left');
        filterOption.classList.add('questionItemOptionImg');
        filterOption.setAttribute('data-kind', item.kind);
        filterOption.src = questionKindItemFilterNormalUrl;
        filterOption.addEventListener('click', () => {

            menuFilterReviewEditor(`kind-${item.kind}`);

            document.querySelectorAll('.menu-option-list')
                .forEach(ele => ele.setAttribute('data-activated', false));
        });
        options.appendChild(filterOption);

        const countDiv = document.createElement('div');
        countDiv.classList.add('centeredDiv');
        countDiv.innerText = '0';
        options.appendChild(countDiv);
        item.countDiv = countDiv;

        const addOption = document.createElement('img');
        addOption.classList.add('questionItemOption');
        addOption.classList.add('right');
        addOption.src = '../images/icons8/id-24717-size-16-color-000000-c2aaa167.png';
        addOption.addEventListener('click', () => appendQuestionObject(item.kind));
        options.appendChild(addOption);

        container.appendChild(holder);
    });
}


// --------------------------------------------------------------------------
// Increase the question-type counter. It represents the number of question
// types present in the exam question list.
// --------------------------------------------------------------------------
function incrementQuestionKindCount(questionKind) {

    const list = questionKindList.filter(kind => kind.kind == questionKind);

    if (list == null || list.length == 0) {
        console.error(`questionKind '${questionKind} not found in questionKindList`);
        return;
    }

    const kindCounter = list[0];

    kindCounter.count = kindCounter.count + 1;
    kindCounter.countDiv.innerText = kindCounter.count;
}


// --------------------------------------------------------------------------
// Decrease the question-type counter. It represents the number of question 
// types present in the exam question list.
// --------------------------------------------------------------------------
function decrementQuestionKindCount(questionKind) {

    const list = questionKindList.filter(kind => kind.kind == questionKind);

    if (list == null || list.length == 0) {
        console.error(`questionKind '${questionKind} not found in questionKindList`);
        return;
    }

    const kindCounter = list[0];

    kindCounter.count = kindCounter.count - 1;
    kindCounter.countDiv.innerText = kindCounter.count;
}