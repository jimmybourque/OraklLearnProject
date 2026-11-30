// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionTextboxExam(q, qTextSpan, qWrapper, index) {

    let notice = translations['createQuestionTextboxNotice'][lang];
    appendQuestionNotice(qTextSpan, notice);

    const answerWrapper = document.createElement('div');
    answerWrapper.id = `question-${q.questionKind}-${index}`;
    answerWrapper.classList.add('answerWrapper');

    const input = document.createElement('input');
    input.id = `question-${q.questionKind}-${index}`;
    input.classList.add("user-input");
    input.classList.add("input-text");
    input.classList.add("text");
    input.type = 'text';
    input.name = `question-${index}`;
    input.autocomplete = 'off';


    input.addEventListener('keydown', (event) => {

        if (done) {
            event.preventDefault();
            event.stopPropagation();
            return;
        }
    });

    input.addEventListener('input', (event) => {

        const value = event.target.value.trim();
        if (value === '')
            unmarkAnswered(qWrapper.id);
        else
            markAnswered(qWrapper.id);
    });

    answerWrapper.appendChild(input);
    qWrapper.appendChild(answerWrapper);
}


// ----------------------------------------------------------
// Display the correct answer and explanation.
// ----------------------------------------------------------
function correctQuestionText(q, qWrapper) {

    const answerWrapper = qWrapper.querySelector(`.answerWrapper`);
    const input = answerWrapper.querySelector('input');

    if (matchWords(input.value.trim(), q.correction.trim())) {

        answerWrapper.classList.add('correct');
        input.classList.add('correct');
        qWrapper.setAttribute('data-state', 'correct');
    } else {

        answerWrapper.classList.add('incorrect');
        input.classList.add('incorrect');

        qWrapper.setAttribute('data-state', 'incorrect');
    }

    // Add the explanation of the correct answer
    const textAnswer = document.createElement('p');
    textAnswer.classList.add('textAnswer');
    textAnswer.classList.add("text");
    textAnswer.textContent = `Réponse: ${q.correction}`;

    qWrapper.appendChild(textAnswer);
}


// ----------------------------------------------------------
// Display the correct level of a question as entirely well 
// or failed.
// ----------------------------------------------------------
function getTextboxCorrectionLevel(questionWrapper, questionData) {

    const answerWrapper = questionWrapper.querySelector(`.answerWrapper`);
    const input = answerWrapper.querySelector('input');

    if (matchWords(input.value.trim(), questionData.correction.trim()))
        return 2;
    else
        return 0;
}
