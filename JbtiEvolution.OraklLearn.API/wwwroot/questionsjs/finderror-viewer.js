function renderFindErrorAffirmation(container, phrase, badWord, correctedWord) {

	container.replaceChildren();

	if (!phrase || !correctedWord) {
		container.textContent = phrase ?? '';
		return;
	}

	const matchIndex = phrase.indexOf(correctedWord);

	if (matchIndex < 0) {
		container.textContent = phrase;
		return;
	}

	container.appendChild(document.createTextNode(phrase.substring(0, matchIndex)));

	const removedWord = document.createElement('span');
	removedWord.style.textDecoration = 'line-through';
	removedWord.textContent = badWord ?? '';
	container.appendChild(removedWord);

	container.appendChild(document.createTextNode('\u00A0'));

	const insertedWord = document.createElement('span');
	insertedWord.style.background = 'yellow';
	insertedWord.textContent = correctedWord;
	container.appendChild(insertedWord);

	container.appendChild(document.createTextNode(phrase.substring(matchIndex + correctedWord.length)));
}


// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionFindErrorExam(q, qTextSpan, qWrapper, index) {

	const affirmDiv = document.createElement('div');
	affirmDiv.id = `affirm-container-${index}`;
	affirmDiv.classList.add('answerWrapper');
	affirmDiv.style.display = 'inline-block';
	affirmDiv.classList.add('text');
	affirmDiv.textContent = q.affirmation;
	qWrapper.appendChild(affirmDiv);
	
	let answersEle = [];
	
	q.answers.forEach((ans, i) => {
		
		const answerWrapper = document.createElement('div');
		answerWrapper.id = `answerwrapper-q${index}-a${i}`;
		answerWrapper.classList.add('answerWrapper');

		const radio = document.createElement('input');
		radio.id = `radio-q${index}-a${i}`;
		radio.classList.add("input-radio");
		radio.classList.add("user-input");
		radio.classList.add("text");
		radio.setAttribute('data-phrase', ans.phrase);
		radio.setAttribute('data-bad-word', ans.reference);
		radio.type = 'radio';
		radio.name = `radio-question-${index}`;
		radio.value = i;
		
		radio.onclick = (e) => {

			if (done) {
				e.preventDefault();
				e.stopPropagation();
				return;
			}

			const inputRadio = document.getElementById(`radio-q${index}-a${i}`);
			const newPhrase = inputRadio.getAttribute('data-phrase');
			const badWord = inputRadio.getAttribute('data-bad-word');
			const affirmation = document.getElementById(`affirm-container-${index}`);
			renderFindErrorAffirmation(affirmation, newPhrase, badWord, ans.answerText);
			
			markAnswered(qWrapper.id);
		}

		answerWrapper.appendChild(radio);

		const labelDiv = document.createElement('div');
		
		const labelStrike = document.createElement('label');
		labelStrike.id = `radiolabelstrike-q${index}-a${i}`;
		labelStrike.htmlFor = radio.id;
		labelStrike.classList.add("text");
		labelStrike.classList.add("strikeline-text");
		labelStrike.textContent = ans.reference;
		labelStrike.style.paddingTop = '2px';
		labelStrike.style.paddingLeft = '5px';
		labelDiv.appendChild(labelStrike);
		
		const label = document.createElement('label');
		label.htmlFor = radio.id;
		label.id = `radiolabenonstrike-q${index}-a${i}`;
		label.classList.add("text");
		label.textContent = ans.answerText;
		label.style.paddingTop = '2px';
		label.style.paddingLeft = '5px';
		labelDiv.appendChild(label);
		
		answerWrapper.appendChild(labelDiv);

		answersEle.push(answerWrapper);
	});

	shuffleArray(answersEle).forEach((ele, i) => qWrapper.appendChild(ele));			
}


// ----------------------------------------------------------
// Display the correct answer and explanation.
// ----------------------------------------------------------
function correctQuestionFindError(q, qWrapper, index) {
	
	let isCorrect = false;
	
	q.answers.forEach((ans, i) => {

		const answerWrapper = document.getElementById(`answerwrapper-q${index}-a${i}`);
		
		const input = document.getElementById(`radio-q${index}-a${i}`);
		const label = document.getElementById(`radiolabelstrike-q${index}-a${i}`);

		if (input.checked && ans.isValid) {
			
			input.classList.add('input-radio-correct');
			isCorrect = true;
			
		} else if (input.checked && !ans.isValid) {
			
			input.classList.add('input-radio-incorrect');
			label.classList.add('strikeline-text');
			
		} else if (!input.checked && ans.isValid) {
			
			input.classList.add('input-radio-incorrect');					
		}

		if (ans.isValid)
			answerWrapper.classList.add('correct');		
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
function getFindErrorCorrectionLevel(questionData, questionIndex) {

	let isCorrect = false;

	questionData.answers.forEach((answerData, answerIndex) => {

		const input = document.getElementById(`radio-q${questionIndex}-a${answerIndex}`);

		if (input.checked && answerData.isValid)
			isCorrect = true;
	});

	return isCorrect ? 2 : 0;
}
