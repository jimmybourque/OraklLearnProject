// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionFlowExam(q, qTextSpan, qWrapper, index) {

	// Add the indication for the user
	let noticeMobility = translations['createQuestionFlowNoticeMobility'][lang];
	let noticeDesktop = translations['createQuestionFlowNoticeDesktop'][lang];
	
	let notice = noticeDesktop;
	
	if (getDeviceType() == 'Android' || getDeviceType() == 'iOS')
		notice = noticeMobility;

	appendQuestionNotice(qTextSpan, notice);


	// Building the question structure
	const flowDiv = document.createElement('div');
	flowDiv.id = `flow-q${index}`;
	flowDiv.classList.add('flow-container');
	qWrapper.appendChild(flowDiv);	

	var boxesEle = [];
	q.answers.forEach((ans, ia) => {
		
		const itemDiv = document.createElement('div');
		itemDiv.id = `flow-q${index}-a${ia}`;	
		itemDiv.classList.add('flow-box');
		itemDiv.draggable = true;
		itemDiv.innerText = ans.answerText;
		itemDiv.setAttribute('data-index', ia + 1);
		itemDiv.setAttribute('data-question', flowDiv.id);
		
		boxesEle.push(itemDiv);				
	});

	shuffleArray(boxesEle).forEach((ele, i) => flowDiv.appendChild(ele));
}


// ----------------------------------------------------------
// Display the correct answer and explanation.
// ----------------------------------------------------------
function correctQuestionFlow(q, qWrapper, index) {

	let validCount = 0;
	let invalidCount = 0;	
	
	const itemDiv = document.getElementById(`flow-q${index}`);
	itemDiv.draggable = false;
		
	q.answers.forEach((ans, ia) => {
		
		const answerDiv = itemDiv.children[ia];
		let sysIndex = answerDiv.getAttribute('data-index');

		answerDiv.innerText = '[' + sysIndex + '] ' + answerDiv.innerText;
		answerDiv.style.color = 'black';
	
		if (sysIndex == ia + 1) {
			validCount += 1;
			answerDiv.style.backgroundColor = '#d4f7d4'; // Green for correct
		} else {
			invalidCount += 1;
			answerDiv.style.backgroundColor = '#eec8c8'; // Red for incorrect
		}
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
function getFlowCorrectionLevel(questionData, questionIndex) {

	let validCount = 0;
	let invalidCount = 0;

	const itemDiv = document.getElementById(`flow-q${questionIndex}`);

	questionData.answers.forEach((answerData, answerIndex) => {

		const answerDiv = itemDiv.children[answerIndex];
		let sysIndex = answerDiv.getAttribute('data-index');

		if (sysIndex == answerIndex + 1)
			validCount += 1;
		else
			invalidCount += 1;
	});

	if (validCount > 0 && invalidCount == 0)
		return 2;
	else if (validCount > 0)
		return 1;
	else
		return 0;
}


function initializeFlow() {
	let draggedElement = null;
	let placeholder = null;
	let offsetX = 0;
	let offsetY = 0;
	let lastPosition = { x: 0, y: 0 };
	let draggedElementId = null;

	document.querySelectorAll('.flow-container').forEach(container => {
		container.addEventListener('mousedown', startDrag, { passive: false });
		container.addEventListener('mousemove', moveDrag, { passive: false });
		container.addEventListener('mouseup', endDrag);
		container.addEventListener('mouseleave', endDrag);

		container.addEventListener('touchstart', startDrag, { passive: false });
		container.addEventListener('touchmove', moveDrag, { passive: false });
		container.addEventListener('touchend', endDrag);

		function startDrag(e) {

			if (done) {
				e.preventDefault();
				e.stopPropagation();
				return;
			}

			const target = e.target.closest('.flow-box');
			if (!target || draggedElement) return;

			e.preventDefault();

			draggedElement = target;
			draggedElementId = target.id;
			
			placeholder = createPlaceholder(target);
			target.classList.add('flow-dragging');

			const rect = target.getBoundingClientRect();
			const { clientX, clientY } = getClientPosition(e);

			// Calculate offsets
			offsetX = clientX - rect.left;
			offsetY = clientY - rect.top;

			// Record initial position
			lastPosition.x = clientX - offsetX;
			lastPosition.y = clientY - offsetY;

			// Set initial dragged element style
			target.style.position = 'fixed';
			target.style.zIndex = '1000';
			updateElementPosition(target, clientX, clientY);

			container.appendChild(placeholder);
		}

		function moveDrag(e) {
			if (!draggedElement) return;

			e.preventDefault();

			const { clientX, clientY } = getClientPosition(e);

			// Use fallback if clientX/clientY are inconsistent
			const x = isNaN(clientX) ? lastPosition.x : clientX - offsetX;
			const y = isNaN(clientY) ? lastPosition.y : clientY - offsetY;

			lastPosition.x = x;
			lastPosition.y = y;

			// Update position of the dragged element
			updateElementPosition(draggedElement, x, y);

			// Update placeholder position
			const afterElement = getDragAfterElement(container, clientY);
			if (afterElement) {
				container.insertBefore(placeholder, afterElement);
			} else {
				container.appendChild(placeholder);
			}
		}

		function endDrag() {

			if (done) {
				e.stopPropagation();
				return;
			}

			if (draggedElementId == null)
				return;

			if (draggedElement && placeholder) {
				container.replaceChild(draggedElement, placeholder);
				draggedElement.style.position = 'static';
				draggedElement.style.zIndex = '';
				draggedElement.style.left = '';
				draggedElement.style.top = '';
				draggedElement.classList.remove('flow-dragging');
			}

			let questionId = document.getElementById(draggedElementId).getAttribute('data-question');
			markAnswered(questionId);
			
			cleanUp();
		}

		function getDragAfterElement(container, y) {
			const elements = [...container.querySelectorAll('.flow-box:not(.flow-dragging)')];
			return elements.reduce((closest, child) => {
				const rect = child.getBoundingClientRect();
				const offset = y - rect.top - rect.height / 2;
				if (offset < 0 && offset > closest.offset) {
					return { offset, element: child };
				}
				return closest;
			}, { offset: Number.NEGATIVE_INFINITY }).element;
		}

		function createPlaceholder(element) {
			const placeholder = document.createElement('div');
			placeholder.classList.add('flow-box');
			placeholder.style.height = '20px';
			placeholder.style.borderColor = 'navy';
			placeholder.style.borderRadius = '5px';
			placeholder.style.borderStyle = 'dashed';
			placeholder.style.borderTopWidth = '2px';
			placeholder.style.borderBottomWidth = '2px';
			placeholder.style.borderLeftWidth = '2px';
			placeholder.style.borderRightWidth = '2px';
			return placeholder;
		}

		function updateElementPosition(element, x, y) {
			// Ensure positions are within container bounds
			const containerRect = element.parentElement.getBoundingClientRect();
			const clampedX = Math.max(containerRect.left, Math.min(x, containerRect.right - element.offsetWidth));
			const clampedY = Math.max(containerRect.top, Math.min(y, containerRect.bottom - element.offsetHeight));

			element.style.left = `${clampedX}px`;
			element.style.top = `${clampedY}px`;
		}

		function getClientPosition(e) {
			if (e.touches) {
				const touch = e.touches[0];
				return { clientX: touch.clientX, clientY: touch.clientY };
			}
			return { clientX: e.clientX, clientY: e.clientY };
		}

		function cleanUp() {
			draggedElement = null;
			placeholder = null;
			offsetX = 0;
			offsetY = 0;
			lastPosition = { x: 0, y: 0 };
		}
	});
}
