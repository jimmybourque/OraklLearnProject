// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionWordboxExam(q, qTextSpan, qWrapper, index) {

    let notice = translations['createQuestionWordboxNotice'][lang];
    appendQuestionNotice(qTextSpan, notice);

    const phraseDiv = document.createElement('div');
    phraseDiv.id = `phrase-container-${index}`;
    phraseDiv.classList.add('answerWrapper');
    phraseDiv.style.display = 'inline-block';
    phraseDiv.classList.add('text');
    const validAnswers = q.answers.filter(ans => ans.isValid == true);
    const phraseParts = q.phrase.split('[%]');

    phraseParts.forEach((part, partIndex) => {
        phraseDiv.appendChild(document.createTextNode(part));

        if (partIndex < validAnswers.length) {
            const answer = validAnswers[partIndex];
            const blank = document.createElement('span');
            blank.id = `missing-word-blank-q${index}-a${partIndex}`;
            blank.classList.add('missing-word-blank');
            blank.setAttribute('data-index', index);
            blank.setAttribute('user-validation', 'invalid');
            blank.setAttribute('data-answer', answer.answerText);
            blank.textContent = '\u00A0';
            phraseDiv.appendChild(blank);
        }
    });

    phraseDiv.addEventListener('dragover', (e) => { e.preventDefault(); });

    phraseDiv.addEventListener('drop', (e) => {

        if (done) {
            e.preventDefault();
            e.stopPropagation();
            return;
        }

        e.preventDefault();

        let source = draggedElement.getAttribute('data-index');
        let destination = e.target.getAttribute('data-index');

        if (source != destination)
            return;

        const word = e.dataTransfer.getData('text');
        e.target.textContent = word;

        // Check if the answer is correct
        if (word === e.target.getAttribute('data-answer'))
            e.target.setAttribute('user-validation', "valid");
        else
            e.target.setAttribute('user-validation', "invalid");

        e.target.setAttribute('user-chosed', "yes");

        markAnswered(qWrapper.id);
    });

    qWrapper.appendChild(phraseDiv);

    // Create word boxes
    const boxesDiv = document.createElement('div');
    boxesDiv.style.marginTop = '20px';

    var shuffle = shuffleArray(q.answers);

    shuffle.forEach((ans, i) => {

        const wordBox = document.createElement('span');
        wordBox.classList.add('missing-word-answer');
        wordBox.setAttribute('data-index', index);
        wordBox.draggable = true;
        wordBox.innerText = ans.answerText;
        wordBox.addEventListener('dragstart', (e) => {
            
            if (done) {
                e.preventDefault();
                e.stopPropagation();
                return;
            }

            e.dataTransfer.setData('text', e.target.textContent);
            draggedElement = e.target;
        });

        boxesDiv.appendChild(wordBox);
    });

    qWrapper.appendChild(boxesDiv);
}


// ----------------------------------------------------------
// Display the correct answer and explanation.
// ----------------------------------------------------------
function correctQuestionWordbox(q, qWrapper, index) {

    var validCount = qWrapper.querySelectorAll('[user-validation="valid"]').length;
    var invalidCount = qWrapper.querySelectorAll('[user-validation="invalid"]').length;

    var validAnswers = q.answers.filter(answer => answer.isValid).length;

    const phraseDiv = document.getElementById(`phrase-container-${index}`);

    if (invalidCount == 0 && validCount == validAnswers) {
        phraseDiv.classList.add('correct');
        qWrapper.setAttribute('data-state', 'correct');
    } else {
        phraseDiv.classList.add('incorrect');
        qWrapper.setAttribute('data-state', 'incorrect');
    }

    // Check if the answer is correct
    const answers = qWrapper.querySelectorAll('[user-validation]');

    answers.forEach((ans, i) => {

        if (ans.getAttribute('user-validation') == 'valid')
            ans.style.backgroundColor = '#d4f7d4'; // Green for correct
        else
            ans.style.backgroundColor = '#eec8c8'; // Red for incorrect
    });
}


// ----------------------------------------------------------
// Display the correct answer and explanation.
// ----------------------------------------------------------
function correctQuestionWordbox(q, qWrapper, index) {

    var validCount = qWrapper.querySelectorAll('[user-validation="valid"]').length;
    var invalidCount = qWrapper.querySelectorAll('[user-validation="invalid"]').length;

    var validAnswers = q.answers.filter(answer => answer.isValid).length;

    const phraseDiv = document.getElementById(`phrase-container-${index}`);

    if (invalidCount == 0 && validCount == validAnswers) {
        phraseDiv.classList.add('correct');
        qWrapper.setAttribute('data-state', 'correct');
    } else {
        phraseDiv.classList.add('incorrect');
        qWrapper.setAttribute('data-state', 'incorrect');
    }

    // Check if the answer is correct
    const answers = qWrapper.querySelectorAll('[user-validation]');

    answers.forEach((ans, i) => {

        if (ans.getAttribute('user-validation') == 'valid')
            ans.style.backgroundColor = '#d4f7d4'; // Green for correct
        else
            ans.style.backgroundColor = '#eec8c8'; // Red for incorrect
    });
}


// ----------------------------------------------------------
// Display the correct level of a question as entirely well, 
// partially well, or failed.
// ----------------------------------------------------------
function getWordboxCorrectionLevel(questionWrapper, questionData) {

    var validCount = questionWrapper.querySelectorAll('[user-validation="valid"]').length;
    var invalidCount = questionWrapper.querySelectorAll('[user-validation="invalid"]').length;
    var validAnswers = questionData.answers.filter(answer => answer.isValid).length;

    if (invalidCount == 0 && validCount == validAnswers)
        return 2;
    else if (validCount > 0)
        return 1;
    else
        return 0;
}
