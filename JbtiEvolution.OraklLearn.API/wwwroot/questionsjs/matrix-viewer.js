// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionMatrixCategoryExam(q, qTextSpan, qWrapper, index) {
	
	let notice = translations['createQuestionMatrixCategoryNotice'][lang];	
	appendQuestionNotice(qTextSpan, notice);


	const matrixDiv = document.createElement('div');
	matrixDiv.id = `matrixcategory-q${index}`;
	matrixDiv.classList.add('matrixContainer');
	matrixDiv.style.gridTemplateRows = `repeat(${q.answers.length}, auto)`;
	matrixDiv.style.gridTemplateColumns = `repeat(${q.references.length + 1}, auto)`;
	matrixDiv.classList.add('matrixRadius');
	qWrapper.appendChild(matrixDiv);	


	const emptyTopLeftDiv = document.createElement('div');
	matrixDiv.appendChild(emptyTopLeftDiv);
		
	q.references = shuffleArray(q.references);
	q.references.forEach((category, i) => {
									
		const titleDiv = document.createElement('div');
		titleDiv.classList.add('matrixHeader');
		matrixDiv.appendChild(titleDiv);
		
		let words = category.split(" ");
		
		words.forEach((word, wi) => {
		
			if (titleDiv.childElementCount > 0) {
				const br = document.createElement('br');
				titleDiv.appendChild(br);
			}		
		
			const wordSpan = document.createElement('span');
			wordSpan.classList.add('text');
			wordSpan.innerText = word;
			titleDiv.appendChild(wordSpan);
		});
	});	
	
	q.answers = shuffleArray(q.answers);
	q.answers.forEach((ans, ia) => {
		
		const answerRow = document.createElement('div');	
		answerRow.id = `matrixcategory-q${index}-a${ia}`;
		answerRow.classList.add('matrixRowTitle');
		answerRow.classList.add('text');
		answerRow.classList.add('matrixRadius');
		answerRow.innerText = ans.answerText;
		matrixDiv.appendChild(answerRow);
						
		q.references.forEach((category, ic) => {
								
			const checkDiv = document.createElement('div');
			checkDiv.id = `matrixcategory-q${index}-a${ia}-c${ic}-div`;					
			checkDiv.classList.add('matrixCell');
			checkDiv.classList.add('matrixRadius');
			matrixDiv.appendChild(checkDiv);
								
			const check = document.createElement('input');	
			check.id = `matrixcategory-q${index}-a${ia}-c${ic}`;					
			check.classList.add('matrixCheckbox');
			check.classList.add('input-checkbox');
			check.classList.add("user-input");					
			check.type = 'checkbox';
			
			check.addEventListener('click', (event) => {

				if (done) {
					event.preventDefault();
					event.stopPropagation();
					return;
				}
			
				// At least one checked box is considered as answered
				let filtered = Array.from(qWrapper.querySelectorAll('.input-checkbox'))
					.filter(input => input.checked);

				if (filtered.length > 0)
					markAnswered(qWrapper.id);
				else
					unmarkAnswered(qWrapper.id);
			});
		
			checkDiv.appendChild(check);

			if (ans.references.includes(category))
				check.setAttribute('data-valid', 'yes');
			else
				check.setAttribute('data-valid', 'no');				
		});				
	});				
}


// ----------------------------------------------------------
// Display the correct answer and explanation.
// ----------------------------------------------------------

function correctQuestionMatrixCategory(q, qWrapper, index) {

	let validCount = 0;
	let invalidCount = 0;			
			
	q.answers.forEach((ans, ia) => {
		
		const answerRow = document.getElementById(`matrixcategory-q${index}-a${ia}`);
			
		let validAnswerCount = 0;
		let anyChecked = false;
		
		q.references.forEach((category, ic) => {
							
			const check = document.getElementById(`matrixcategory-q${index}-a${ia}-c${ic}`);
			const checkDiv = document.getElementById(`matrixcategory-q${index}-a${ia}-c${ic}-div`);
			
			let isValid = check.getAttribute('data-valid');

			if (check.checked)
				anyChecked = true;
			
			if ((isValid == 'yes' && check.checked) || (isValid == 'no' && !check.checked)) {
				
				checkDiv.style.backgroundColor = '#d4f7d4'; // Green for correct
				
				if (isValid == 'yes' && check.checked)
					validAnswerCount += 1;
				else
					invalidCount += 1;
			} else {
				
				checkDiv.style.backgroundColor = '#eec8c8'; // Red for incorrect
				invalidCount += 1;
			}
		});

		if (anyChecked)
			validCount += validAnswerCount;
	});
	
	if (validCount > 0 && invalidCount == 0) {
		qWrapper.setAttribute('data-state', 'correct');
	} else if (validCount > 0) {
		qWrapper.setAttribute('data-state', 'incorrect');		
	}
}


// ----------------------------------------------------------
// Display the correct level of a question as entirely well, 
// partially well, or failed.
// ----------------------------------------------------------
function getMatrixCategoryCorrectionLevel(questionData, questionIndex) {

	let validCount = 0;
	let invalidCount = 0;

	questionData.answers.forEach((answerData, answerIndex) => {

		let validAnswerCount = 0;
		let anyChecked = false;

		questionData.references.forEach((categoryData, categoryIndex) => {

			const check = document.getElementById(`matrixcategory-q${questionIndex}-a${answerIndex}-c${categoryIndex}`);

			let isValid = check.getAttribute('data-valid');

			if (check.checked)
				anyChecked = true;

			if ((isValid == 'yes' && check.checked) || (isValid == 'no' && !check.checked)) {

				if (isValid == 'yes' && check.checked)
					validAnswerCount += 1;
				else
					invalidCount += 1;
			} else {
				invalidCount += 1;
			}
		});

		if (anyChecked)
			validCount += validAnswerCount;
	});

	if (validCount > 0 && invalidCount == 0)
		return 2;
	else if (validCount > 0)
		return 1;
	else
		return 0;
}
