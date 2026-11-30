// --------------------------------------------------------
// After the AI has analyzed the user's book subject, 
// display a list of optimized book subjects.
// --------------------------------------------------------
function renderSubjectSelect() {

    container = createUserInputsView('viewSubjectSelectOptions');
    container.id = 'renderSubjectSelect';
    container.classList.add('user-input');

    const header = document.createElement('div');
    header.classList.add('view-description');
    header.innerText = translationsbd['subjectChoiceHeader'][lang];
    container.appendChild(header);

    container.appendChild(renderAssistantSubjects(subjects.assistants));
    container.appendChild(renderUserSubject(subjects.user));

    return container;
}


// --------------------------------------------------------
// Create the list of optimized book subjects  
// --------------------------------------------------------
function renderAssistantSubjects(subjects) {

    const container = document.createElement('div');
    container.classList.add('choices-area');

    const header = document.createElement('div');
    header.classList.add('header');
    header.innerText = translationsbd['subjectAssistant'][lang];
    container.appendChild(header);

    subjects.forEach((subject, index) => {

        const choice = document.createElement('div');
        choice.classList.add('choice');
        container.appendChild(choice);

        const radio = document.createElement('input');
        radio.id = `subject-choice-${index}`;
        radio.type = 'radio';
        radio.name = 'subject-choices';
        choice.appendChild(radio);

        const label = document.createElement('label');
        label.id = `${radio.id}-value`;
        label.htmlFor = `subject-choice-${index}`;
        label.innerText = subject;
        label.style.paddingTop = '2px';
        label.style.marginLeft = '5px';
        choice.appendChild(label);
    });

    return container;
}


// --------------------------------------------------------
// Create the list of the user’s subject (only one option)
// --------------------------------------------------------
function renderUserSubject(subject) {

    const container = document.createElement('div');
    container.classList.add('choices-area');
    container.style.marginTop = '10px';

    const header = document.createElement('div');
    header.classList.add('header');
    header.innerText = translationsbd['subjectUser'][lang];
    container.appendChild(header);

    const choice = document.createElement('div');
    choice.classList.add('choice');
    container.appendChild(choice);

    const radio = document.createElement('input');
    radio.id = 'subject-choice-user';
    radio.type = 'radio';
    radio.name = 'subject-choices';
    choice.appendChild(radio);

    const label = document.createElement('label');
    label.id = `${radio.id}-value`;
    label.htmlFor = 'subject-choice-user';
    label.innerText = subject;
    label.style.paddingTop = '2px';
    label.style.marginLeft = '5px';
    choice.appendChild(label);

    return container;
}


// ----------------------------------------------
// Be sure that all values comply with the business rules.
// ----------------------------------------------
function validUserSubjectData() {

    const choices = document.querySelectorAll('[name="subject-choices"]');
    const selected = document.querySelector('[name="subject-choices"]:checked');

    if (!selected) {

        choices[0].focus();
        choices[0].scrollIntoView({ behavior: "smooth", block: "center" });

        markMissingCheckes(choices);
        return false;
    }

    return true;
}


// ----------------------------------------------
// The selected subject from the list replaces the user input
// ----------------------------------------------
function saveUserSubjectData() {

    const selected = document.querySelector('[name="subject-choices"]:checked');

    if (selected) {
        const value = document.getElementById(`${selected.id}-value`);

        if (!value)
            console.error(`Element-Id ${selected.id}-value not found`);

        localStorage.setItem(dataPrefixTopic + 'txtSubject', value.innerText);
    }
}