var draggingLetterId = null;


// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionScrambledExam(q, qTextSpan, qWrapper, index) {

    // Add the instruction for the user
    let noticeText;

    if (getDeviceType() == 'Android' || getDeviceType() == 'iOS')
        noticeText = translations['scrambledNoticeAndroid'][lang];
    else
        noticeText = translations['scrambledNoticeDesktop'][lang];

    appendQuestionNotice(qTextSpan, noticeText);


    const lettersDiv = document.createElement('div');
    lettersDiv.id = `question-q${index}-letters`;
    lettersDiv.classList.add('shuffled-letters-container');
    qWrapper.appendChild(lettersDiv);

    const resultDiv = document.createElement('div');
    resultDiv.id = `question-q${index}-result`;
    resultDiv.classList.add('shuffled-letters-container');
    qWrapper.appendChild(resultDiv);

    scrambledCreate(q.correction, index);
}


// ----------------------------------------------------------
// Display the correct answer and explanation.
// ----------------------------------------------------------
function correctQuestionScrambled(q, qWrapper, index) {

    function replaceSpecialChar(char) {

        if (char == '_')
            return ' ';

        return char;
    }

    const resultContainer = document.getElementById(`question-q${index}-result`);

    let isValid = resultContainer.getAttribute('data-isvalid');
    let isCorrect = isValid == 'yes';

    if (isCorrect) {
        qWrapper.setAttribute('data-state', 'correct');
    } else {
        qWrapper.setAttribute('data-state', 'incorrect');
    }

    // The correct position of each letter is validated
    Array.from(resultContainer.children).forEach((child, index) => {

        if (q.correction[index] == replaceSpecialChar(child.textContent))
            child.classList.add('correct');
        else
            child.classList.add('incorrect');
    });

    // Add the explanation of the correct answer
    const textAnswer = document.createElement('p');
    textAnswer.classList.add('textAnswer');
    textAnswer.classList.add("text");
    textAnswer.textContent = `Réponse: ${q.correction}`;

    qWrapper.appendChild(textAnswer);
}


// ----------------------------------------------------------
// Display the correct level of a question as entirely well, 
// partially well, or failed.
// ----------------------------------------------------------
function getScrambledCorrectionLevel(questionData, questionIndex) {

    let validAnswerCount = 0;
    const resultContainer = document.getElementById(`question-q${questionIndex}-result`);

    // The correct position of each letter is validated
    Array.from(resultContainer.children).forEach((child, index) => {

        if (questionData.correction[index] == child.textContent)
            validAnswerCount += 1;
    });

    if (validAnswerCount == questionData.correction.length)
        return 2;
    else if (validAnswerCount > 0)
        return 1;
    else
        return 0;
}


// --------------------------------------------------------
// Shuffle the letters
// --------------------------------------------------------
function shuffleWord(array) {
    var result = array.sort(() => Math.random() - 0.7);
    var result = result.sort(() => Math.random() - 0.3);
    return result.sort(() => Math.random() + 17);
}


// --------------------------------------------------------
// Create the shuffled boxes for drag and drop
// --------------------------------------------------------
function scrambledCreate(word, questionIndex) {

    word = word.replace(/ /g, '_');

    const lettersContainer = document.getElementById(`question-q${questionIndex}-letters`);
    const resultContainer = document.getElementById(`question-q${questionIndex}-result`);
    resultContainer.setAttribute('data-word', word);

    const shuffledLetters = shuffleWord(word.split(""));
    shuffledLetters.forEach((letter, index) => {

        const letterElement = scrambledCreateLetter(questionIndex, index, letter);

        if (getDeviceType() === 'Android' || getDeviceType() === 'iOS') {

            letterElement.addEventListener('click', (e) => scrambledTouchClick(e, letterElement));

        } else {

            letterElement.addEventListener('dragstart', (event) => {

                if (done) {
                    event.preventDefault();
                    event.stopPropagation();
                    return;
                }

                draggingLetterId = letterElement.id;
            });
        }

        lettersContainer.appendChild(letterElement);
    });

    for (let i = 0; i < word.length; i++) {
        const dropzone = document.createElement("div");
        dropzone.id = `question-q${questionIndex}-drop${i}`;
        dropzone.classList.add('shuffled-letters-dropzone');
        dropzone.classList.add('shuffled-letters-letter');
        dropzone.setAttribute('data-question', questionIndex);
        dropzone.setAttribute('data-zone', 'drop');
        dropzone.dataset.index = i;
        dropzone.draggable = true;


        if (getDeviceType() == 'Android') {

            // Touch events for drop
            dropzone.addEventListener('click', (e) => scrambledTouchClick(e, dropzone));

        } else if (getDeviceType() === 'iOS') {
            // Same as Android path
            dropzone.addEventListener('click', (e) => scrambledTouchClick(e, dropzone));

        } else {

            dropzone.addEventListener('dragstart', (event) => {

                if (done) {
                    event.preventDefault();
                    event.stopPropagation();
                    return;
                }

                draggingLetterId = dropzone.id;
            });

            dropzone.addEventListener('dragover', (event) => {
                event.preventDefault();
            });

            dropzone.addEventListener('drop', (event) => {

                event.preventDefault();

                if (done) {
                    event.preventDefault();
                    event.stopPropagation();
                    return;
                }

                if (draggingLetterId)
                    scrambledLettersHandleDrop(draggingLetterId, dropzone.id);
            });
        }

        resultContainer.appendChild(dropzone);
    }
}


// ----------------------------------------------------------
// Handles touch or click events for scrambled letters, 
// enabling dragging and dropping interactions.
// ----------------------------------------------------------
function scrambledTouchClick(event, letterElement) {

    event.preventDefault();

    if (draggingLetterId == null ||
        letterElement.getAttribute('data-zone') == 'drag') {

        // Reset the previous selection
        if (draggingLetterId != null) {
            let letterDiv = document.getElementById(draggingLetterId);
            letterDiv.style.backgroundColor = '#eee';
            letterDiv.style.color = 'black';
        }

        draggingLetterId = letterElement.id;

        // Highlight the dragged letter
        let letterDiv = document.getElementById(draggingLetterId);
        letterDiv.style.backgroundColor = 'navy';
        letterDiv.style.color = 'white';

    } else if (draggingLetterId != null &&
        letterElement.getAttribute('data-zone') == 'drop' &&
        draggingLetterId != letterElement.id) {

        scrambledLettersHandleDrop(draggingLetterId, letterElement.id);

        draggingLetterId = null;
    }
}


// ----------------------------------------------------------
// Handles the drop logic for scrambled letters, managing 
// source and target updates, and validating the result.
// ----------------------------------------------------------
function scrambledLettersHandleDrop(sourceId, targetId) {

    const source = document.getElementById(sourceId);
    const target = document.getElementById(targetId);
    const questionSrc = source.getAttribute('data-question');
    const indexSrc = source.getAttribute('data-index');
    const indexTar = target.getAttribute('data-index');
    const questionTar = target.getAttribute('data-question');
    const letter = source.textContent;

    if (target.getAttribute('data-zone') != 'drop')
        return;

    console.log(`drop blend word: src=${source.id} tar=${target.id} q=${questionSrc}`);

    if (questionSrc != questionTar) {
        console.log('Drag started from another question can not be dropped');
        return;
    }

    if (letter == null || letter.length == 0) {
        console.log('Empty source cannot be dropped');
        return;
    }

    source.textContent = ''; // Vide la case source
    source.style.backgroundColor = 'white';

    // If the target is a drop zone
    if (target.classList.contains("shuffled-letters-dropzone")) {

        // If a letter already exists in the target drop zone
        const existingLetter = target.textContent;
        const existingIndex = target.getAttribute('data-index');

        console.log(`Existing letter: ${existingLetter}@${existingIndex}`);

        if (existingLetter) {
            console.log(`Existing letter: ${existingLetter}@${existingIndex}`);

            const existingElement = document.getElementById(`question-q${questionSrc}-drag${indexTar}`);
            existingElement.textContent = existingLetter;
            existingElement.style.backgroundColor = '#eee';
            existingElement.style.color = 'black';
        }

        target.setAttribute('data-index', indexSrc);
        target.textContent = letter;
        target.style.backgroundColor = '#eee';
        target.style.color = 'black';

        scrambledCheckIsValid(questionTar);
    }
}


// ----------------------------------------------------------
// Creates a draggable letter element for a scrambled 
// question, assigning attributes and styles.
// ----------------------------------------------------------
function scrambledCreateLetter(questionIndex, index, letter) {

    const element = document.createElement("div");
    element.classList.add('shuffled-letters-letter');
    element.textContent = letter;
    element.draggable = true;
    element.dataset.letter = letter;
    element.id = `question-q${questionIndex}-drag${index}`;
    element.setAttribute('data-question', questionIndex);
    element.setAttribute('data-zone', 'drag');
    element.setAttribute('data-index', index);

    return element;
}


// ----------------------------------------------------------
// Validates the current word formed in a scrambled question 
// against the target word and updates its validity status.
// ----------------------------------------------------------
function scrambledCheckIsValid(questionIndex) {

    const resultContainer = document.getElementById(`question-q${questionIndex}-result`);
    let word = resultContainer.getAttribute('data-word');

    const currentWord = Array.from(resultContainer.children)
        .map((zone) => zone.textContent)
        .join("");

    let isValid = currentWord === word ? 'yes' : 'no';
    resultContainer.setAttribute('data-isvalid', isValid);
}


// ----------------------------------------------------------
// Restores the user's scrambled question state by updating
// drop zones and adjusting drag zone letters.
// ----------------------------------------------------------
function scrambledRestoreUserState(states) {

    const scrambledLetters = document.querySelectorAll('.shuffled-letters-dropzone');

    scrambledLetters.forEach(letter => {

        let l = states[letter.id];
        letter.textContent = l;

        if (l != '') {
            letter.style.backgroundColor = '#eee';

            let questionId = letter.getAttribute('data-question');

            // We remove the letter from the drag zone
            let query = `.shuffled-letters-letter[data-zone="drag"][data-question="${questionId}"][data-letter="${l}"]:not([initiated])`;
            const pickZoneLetter = document.querySelector(query);

            if (pickZoneLetter) {
                pickZoneLetter.textContent = '';
                pickZoneLetter.style.backgroundColor = 'white';
                pickZoneLetter.setAttribute('initiated', null);
            }

        } else {
            letter.style.backgroundColor = 'white';
        }
    });
}
