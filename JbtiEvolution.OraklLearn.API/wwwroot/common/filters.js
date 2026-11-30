function filterReviewViewer(mode) {

	console.log(`Incorrect filter fire (viewer) [mode=${mode}]`);

	// Si mode est null, on release le filtre.
	// Si mode == au last, ceci revient à dire que l'on veut le désactiver.
	if (mode == null)
		mode = lastReviewFilterMode;
	
	let atLeastOne = false;
	
	data.questions.forEach((q, index) => {

		let questionId = `question-${index}`;
		
		const wrapper = document.getElementById(questionId);
		let state = wrapper.getAttribute('data-state');
		let flag = wrapper.getAttribute('data-user-flag');
		
		if (lastReviewFilterMode == mode) {
			atLeastOne = true;
			wrapper.style.display = null;			
		} else if ((mode == 'correct' || mode == 'incorrect') && (state == mode)) {
			atLeastOne = true;
			wrapper.style.display = null;
		} else if ((mode == 'flagged') && (flag == 'yes')) {
			atLeastOne = true;
			wrapper.style.display = null;
		} else {
			wrapper.style.display = 'none';
		}
	});


	console.log(`At least one question has been filtered: ${atLeastOne}`);	
	
	// Display the 'no-question' at the beginning of the list
	const noQuestion = document.getElementById('noQuestion');	
	const examForm = document.getElementById('examFormQuestions');
	examForm.removeChild(noQuestion);
	examForm.insertBefore(noQuestion, examForm.firstChild);

	const noQuestionText = document.getElementById('noQuestionText');
	
	if (mode == 'correct')
		noQuestionText.innerText = translations['noQuestionCorrect'][lang];
	else if (mode == 'incorrect')
		noQuestionText.innerText = translations['noQuestionIncorrect'][lang];
	else if (mode == 'flagged')
		noQuestionText.innerText = translations['noQuestionFlagged'][lang];
	
	if (atLeastOne == true)
		noQuestion.style.display = 'none';
	else
		noQuestion.style.display = 'block';		
	
	if (lastReviewFilterMode == mode)
		lastReviewFilterMode = null;
	else
		lastReviewFilterMode = mode;
	
	return lastReviewFilterMode;
}