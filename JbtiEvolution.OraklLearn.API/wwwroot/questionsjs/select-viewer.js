// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionSelectExam(q, qTextSpan, qWrapper, index) {
	
	let notice = translations['createQuestionSelectNotice'][lang];
	
	if (q.questionKind === 'select')
		appendQuestionNotice(qTextSpan, notice);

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
		radio.type = 'radio';
		radio.name = `question-${index}`;
		radio.value = i;
		
		radio.onclick = () => {

			if (done) {
				event.preventDefault();
				event.stopPropagation();
				return;
			}

			markAnswered(qWrapper.id);
		}

		answerWrapper.appendChild(radio);

		const label = document.createElement('label');
		label.htmlFor = radio.id;
		label.id = `label-q${index}-a${i}`;
		label.classList.add("text");
		label.textContent = ans.answerText;
		label.style.paddingTop = '2px';
		label.style.paddingLeft = '5px';
		answerWrapper.appendChild(label);

		answersEle.push(answerWrapper);
	});
	
	shuffleArray(answersEle).forEach((ele, i) => qWrapper.appendChild(ele));
}


// ----------------------------------------------------------
// Display the correct answer and explanation.
// ----------------------------------------------------------
function correctQuestionSelect(q, qWrapper, index) {		

	let isCorrect = false;
	
	q.answers.forEach((ans, i) => {

		const answerWrapper = document.getElementById(`answerwrapper-q${index}-a${i}`);
		
		const input = document.getElementById(`radio-q${index}-a${i}`);
		const label = document.getElementById(`label-q${index}-a${i}`);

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
function getSelectCorrectionLevel(questionData, questionIndex) {

	let isCorrect = false;

	questionData.answers.forEach((answerData, answerIndex) => {

		const input = document.getElementById(`radio-q${questionIndex}-a${answerIndex}`);

		if (input.checked && answerData.isValid)
			isCorrect = true;
	});

	return isCorrect ? 2 : 0;
}
