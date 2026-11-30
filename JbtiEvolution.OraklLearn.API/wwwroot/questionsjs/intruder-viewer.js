// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionIntruderExam(q, qTextSpan, qWrapper, index) {

    let answersEle = [];

    const choicesContainer = document.createElement('div');
    choicesContainer.classList.add('intruder-container');

    q.answers.forEach((ans, i) => {

        const answerWrapper = document.createElement('div');
        answerWrapper.id = `answerwrapper-q${index}-a${i}`;
        answerWrapper.classList.add('answerWrapper');
        answerWrapper.classList.add('intruder-choice');
        answerWrapper.setAttribute('data-isvalid', ans.isValid);
        answerWrapper.innerText = ans.answerText;

        answerWrapper.onclick = (e) => {

            if (done) {
                e.preventDefault();
                e.stopPropagation();
                return;
            }

            const choices = choicesContainer.querySelectorAll('.intruder-choice');
            choices.forEach(c => c.classList.remove('intruder-selected'));

            answerWrapper.classList.add('intruder-selected');
        }

        answersEle.push(answerWrapper);
    });

    shuffledEle = shuffleArray(answersEle);
    shuffledEle.forEach((ele, i) => choicesContainer.appendChild(ele));

    qWrapper.appendChild(choicesContainer);
}


// ----------------------------------------------------------
// Display the correct answer and explanation.
// ----------------------------------------------------------
function correctQuestionIntruder(q, qWrapper, index) {

    let isCorrect = false;

    q.answers.forEach((ans, i) => {

        const answerWrapper = document.getElementById(`answerwrapper-q${index}-a${i}`);
        let selected = answerWrapper.classList.contains('intruder-selected');

        if (selected) {

            if (ans.isValid) {
                answerWrapper.classList.add('correct');
                isCorrect = true;
            } else {
                answerWrapper.classList.add('incorrect');
            }

        } else if (ans.isValid) {
            answerWrapper.classList.add('incorrect');
        }
    });

    if (isCorrect)
        qWrapper.setAttribute('data-state', 'correct');
    else
        qWrapper.setAttribute('data-state', 'incorrect');
}


// ----------------------------------------------------------
// Display the correct level of a question as entirely well
// or failed.
// ----------------------------------------------------------
function getIntruderCorrectionLevel(questionData, questionIndex) {

    let isCorrect = false;

    questionData.answers.forEach((answerData, answerIndex) => {

        const answerWrapper = document.getElementById(`answerwrapper-q${questionIndex}-a${answerIndex}`);
        let selected = answerWrapper.classList.contains('intruder-selected');

        if (selected && answerData.isValid)
            isCorrect = true;
    });

    if (isCorrect)
        return 2;
    else
        return 0;
}