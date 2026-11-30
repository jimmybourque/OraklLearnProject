// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionChoicesExam(q, qTextSpan, qWrapper, index) {

	let validCount = q.answers.filter(item => item.isValid).length;
	
	let notice = translations['createQuestionChoicesNotice'][lang]
		.replace('%count%', validCount);
	
	appendQuestionNotice(qTextSpan, notice);

	let answersEle = [];
	
	q.answers.forEach((ans, i) => {

		const answerWrapper = document.createElement('div');
		answerWrapper.id = `answerwrapper-q${index}-a${i}`;
		answerWrapper.classList.add('answerWrapper');

		const checkbox = document.createElement('input');
		checkbox.id = `checkbox-q${index}-a${i}`;
		checkbox.classList.add("answer");
		checkbox.classList.add("input-checkbox");
		checkbox.classList.add("user-input");
		checkbox.classList.add("text");
		checkbox.type = 'checkbox';
		checkbox.name = `question-${index}`;
		
		checkbox.addEventListener('click', (event) => {

			if (done) {
				event.preventDefault();
				event.stopPropagation();
				return;
			}

			// At least one checked option is considered as answered
			let filtered = Array.from(qWrapper.querySelectorAll('.answer'))
				.filter(input => input.checked);

			if (filtered.length > 0)
				markAnswered(qWrapper.id);
			else
				unmarkAnswered(qWrapper.id);
		});

		answerWrapper.appendChild(checkbox);

		const label = document.createElement('label');
		label.id = `label-q${index}-a${i}`;
		label.textContent = ans.answerText;					
		label.classList.add("text");
		label.style.paddingTop = '2px';
		label.style.paddingLeft = '5px';
		label.htmlFor = checkbox.id;
		answerWrapper.appendChild(label);

		answersEle.push(answerWrapper);
	});
				
	shuffleArray(answersEle).forEach((ele, i) => qWrapper.appendChild(ele));
}


// ----------------------------------------------------------
// Display the correct answer and explanation.
// ----------------------------------------------------------
function correctQuestionChoices(q, qWrapper, index) {	

	var atLeastOneCorrect = false;
	var anyIncorrect = false;

	q.answers.forEach((ans, i) => {

		const answerWrapper = document.getElementById(`answerwrapper-q${index}-a${i}`);
		
		const input = document.getElementById(`checkbox-q${index}-a${i}`);
		const label = document.getElementById(`label-q${index}-a${i}`);

		if (input.checked && ans.isValid) {
			
			input.classList.add('input-checkbox-correct');
			atLeastOneCorrect = true;
		
		} else if (input.checked && !ans.isValid) {
		
			input.classList.add('input-checkbox-incorrect');
			label.classList.add('strikeline-text');
			anyIncorrect = true;
		
		} else if (!input.checked && ans.isValid) {
		
			input.classList.add('input-checkbox-incorrect');
			anyIncorrect = true;
		}

		if (ans.isValid)
			answerWrapper.classList.add('correct');
	});

	if (!anyIncorrect) {
		qWrapper.setAttribute('data-state', 'correct');
	}
	else if (atLeastOneCorrect) {
		qWrapper.setAttribute('data-state', 'incorrect');
	}
}


// ----------------------------------------------------------
// Display the correct level of a question as entirely well, 
// partially well, or failed.
// ----------------------------------------------------------
function getChoicesCorrectionLevel(questionData, questionIndex) {

	var atLeastOneCorrect = false;
	var anyIncorrect = false;

	questionData.answers.forEach((answerData, answerIndex) => {

		const input = document.getElementById(`checkbox-q${questionIndex}-a${answerIndex}`);

		if (input.checked && answerData.isValid) {
			atLeastOneCorrect = true;
		} else if (input.checked && !answerData.isValid) {
			anyIncorrect = true;
		} else if (!input.checked && answerData.isValid) {
			anyIncorrect = true;		}
	});

	if (atLeastOneCorrect && !anyIncorrect)
		return 2;
	else if (atLeastOneCorrect)
		return 1;
	else
		return 0;
}
