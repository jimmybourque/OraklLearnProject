var draggingId = null;
var lineLinkLayoutRefreshInstalled = false;


function ensureLineLinkLayoutRefresh() {

    if (lineLinkLayoutRefreshInstalled)
        return;

    lineLinkLayoutRefreshInstalled = true;

    const refresh = () => {
        requestAnimationFrame(() => redrawAllLineLinkCanvases());
    };

    window.addEventListener('resize', refresh);
    window.addEventListener('orientationchange', () => setTimeout(refresh, 50));

    if (window.visualViewport)
        window.visualViewport.addEventListener('resize', refresh);
}


function resizeLineLinkCanvas(canvas) {

    if (!canvas || !canvas.parentElement)
        return null;

    const containerRect = canvas.parentElement.getBoundingClientRect();
    const cssWidth = Math.max(Math.ceil(containerRect.width), 1);
    const cssHeight = Math.max(Math.ceil(containerRect.height), 1);
    const devicePixelRatioValue = Math.max(window.devicePixelRatio || 1, 1);
    const pixelWidth = Math.max(Math.round(cssWidth * devicePixelRatioValue), 1);
    const pixelHeight = Math.max(Math.round(cssHeight * devicePixelRatioValue), 1);

    if (canvas.width !== pixelWidth || canvas.height !== pixelHeight) {
        canvas.width = pixelWidth;
        canvas.height = pixelHeight;
    }

    canvas.style.width = `${cssWidth}px`;
    canvas.style.height = `${cssHeight}px`;
    canvas.dataset.cssWidth = cssWidth;
    canvas.dataset.cssHeight = cssHeight;

    const ctx = canvas.getContext('2d');
    ctx.setTransform(devicePixelRatioValue, 0, 0, devicePixelRatioValue, 0, 0);

    return {
        cssWidth: cssWidth,
        cssHeight: cssHeight,
        ctx: ctx
    };
}


function redrawLineLinkCanvas(canvasId) {

    const canvas = document.getElementById(canvasId);

    if (!canvas)
        return;

    const drawnLines = lineLinkCanvasContexts[canvasId];

    if (!drawnLines)
        return;

    const size = resizeLineLinkCanvas(canvas);

    if (!size)
        return;

    size.ctx.clearRect(0, 0, size.cssWidth, size.cssHeight);

    Object.values(drawnLines).forEach(line => {

        const source = document.getElementById(line.sourceId);
        const target = document.getElementById(line.targetId);

        if (!source || !target)
            return;

        line.start = getDotCenter(source, 'left', canvas);
        line.end = getDotCenter(target, 'right', canvas);

        drawLine(line.start, line.end, line.color, size.ctx);
    });
}


function redrawAllLineLinkCanvases() {

    document.querySelectorAll('.lineLinkContainer').forEach(container => {
        const canvasId = container.getAttribute('data-canvas');

        if (canvasId)
            redrawLineLinkCanvas(canvasId);
    });
}


// ----------------------------------------------------------
// Create the question user-view
// ----------------------------------------------------------
function createQuestionLineLinkExam(q, qTextSpan, qWrapper, index) {

    // Add the instruction for the user
    let noticeDesktop = translations['questionLineLinkNoticeDesktop'][lang];
    let noticeMobility = translations['questionLineLinkNoticeMobility'][lang];

    let notice = noticeDesktop;

    if (getDeviceType() == 'Android' || getDeviceType() == 'iOS')
        notice = noticeMobility;

    appendQuestionNotice(qTextSpan, notice);


    // Constructing the question structure
    const containerDiv = document.createElement('div');
    containerDiv.id = `linelink-q${index}`;
    containerDiv.classList.add('lineLinkContainer');
    containerDiv.setAttribute('data-canvas', `linelink-q${index}-canvas`);
    qWrapper.appendChild(containerDiv);

    // Create the drawing area for the lines
    const canvas = document.createElement('canvas');
    canvas.id = `linelink-q${index}-canvas`;
    containerDiv.appendChild(canvas);

    const leftColumn = document.createElement('div');
    leftColumn.classList.add('lineLinkColumn');
    leftColumn.classList.add('lineLinkLeftColumn');
    leftColumn.classList.add("text");
    containerDiv.appendChild(leftColumn);

    const spaceDiv = document.createElement('div');
    spaceDiv.style.minWidth = '20px';
    containerDiv.appendChild(spaceDiv);

    const rightColumn = document.createElement('div');
    rightColumn.classList.add('lineLinkColumn');
    rightColumn.classList.add('lineLinkRightColumn');
    rightColumn.classList.add("text");
    containerDiv.appendChild(rightColumn);

    var colors = ['#540000', '#003B00', '#000054', '#973000', '#540000', '#003B00', '#000054', '#973000'];

    let leftEle = [];
    let rightEle = [];
    let explanation = '';

    shuffleArray(q.answers).forEach((ans, i) => {

        // Left part
        const leftHolder = document.createElement('div');
        leftHolder.id = `linelinkholder-q${index}-src${i}`;
        leftHolder.classList.add('lineLinkHolder');
        leftHolder.classList.add('lineLinkHolderLeft');

        const leftText = document.createElement('div');
        leftText.style.textAlign = 'right';
        leftText.style.direction = 'rtl';
        leftText.classList.add('wrap-text');
        leftText.innerText = ans.answerText;

        // > Left dot
        const leftDot = document.createElement('div');
        leftDot.classList.add('lineLinkDot');
        leftDot.id = `linelink-q${index}-src${i}`;
        leftDot.setAttribute('data-canvas', `linelink-q${index}-canvas`);
        leftDot.setAttribute('data-color', colors[i]);
        leftDot.draggable = true;

        leftHolder.appendChild(leftText);
        leftHolder.appendChild(leftDot);


        // Right part
        const rightHolder = document.createElement('div');
        rightHolder.id = `linelinkholder-q${index}-dst${i}`;
        rightHolder.classList.add('lineLinkHolder');
        rightHolder.classList.add('lineLinkHolderRight');

        const rightText = document.createElement('div');
        rightText.classList.add('wrap-text');
        rightText.innerText = ans.reference;

        // > Right dot
        const rightDot = document.createElement('div');
        rightDot.classList.add('lineLinkDot');
        rightDot.id = `linelink-q${index}-dst${i}`;
        rightDot.setAttribute('data-canvas', `linelink-q${index}-canvas`);
        rightDot.draggable = true;

        rightHolder.appendChild(rightDot);
        rightHolder.appendChild(rightText);

        leftEle.push(leftHolder);
        rightEle.push(rightHolder);

        explanation = (explanation + ' ' + ans.phrase).trim();

    });

    leftEle.forEach((ele, i) => leftColumn.appendChild(ele));
    leftEle[rightEle.length - 1].style.borderBottom = 'none';

    rightEle = shuffleArray(rightEle);
    rightEle.forEach((ele, i) => rightColumn.appendChild(ele));
    rightEle[rightEle.length - 1].style.borderBottom = 'none';

    q.explanation = explanation;

    requestAnimationFrame(() => requestAnimationFrame(() => redrawLineLinkCanvas(canvas.id)));
}


// ----------------------------------------------------------
// Display the correct answer and explanation.
// ----------------------------------------------------------
function correctQuestionLineLink(q, qWrapper, index) {

    let validCount = 0;
    let invalidCount = 0;

    // Get the canvas data context
    let canvasId = `linelink-q${index}-canvas`;
    var drawnLines = lineLinkCanvasContexts[canvasId];

    const canvasObj = document.getElementById(canvasId);
    canvasObj.style.zIndex = 100;

    // Validate that the links are completed and valid
    q.answers.forEach((ans, i) => {

        let sourceId = `linelink-q${index}-src${i}`;
        let targetId = `linelink-q${index}-dst${i}`;

        const srcHolder = document.getElementById(`linelinkholder-q${index}-src${i}`);
        const dstHolder = document.getElementById(`linelinkholder-q${index}-dst${i}`);

        let found = false;
        Object.keys(drawnLines).forEach(key => {

            // We are looking for the left word
            if (drawnLines[key].sourceId == sourceId) {

                found = true;

                if (drawnLines[key].targetId == targetId) {
                    srcHolder.style.backgroundColor = '#d4f7d4'; // Green for correct
                    dstHolder.style.backgroundColor = '#d4f7d4';
                    validCount += 1;
                } else {
                    srcHolder.style.backgroundColor = '#eec8c8'; // Red for incorrect
                    dstHolder.style.backgroundColor = '#eec8c8';
                    invalidCount += 1;
                }
            }
        });

        if (!found) {
            srcHolder.style.backgroundColor = '#eec8c8'; // Red for incorrect
            dstHolder.style.backgroundColor = '#eec8c8';
            invalidCount += 1;
        }
    });

    if (validCount == q.answers.length) {
        qWrapper.setAttribute('data-state', 'correct');
    } else if (validCount > 0) {
        qWrapper.setAttribute('data-state', 'incorrect');
    }
}


// ----------------------------------------------------------
// Display the correct level of a question as entirely well, 
// partially well, or failed.
// ----------------------------------------------------------
function getLineLinkCorrectionLevel(questionData, questionIndex) {

    let validCount = 0;
    let invalidCount = 0;

    // Get the canvas data context
    let canvasId = `linelink-q${questionIndex}-canvas`;
    var drawnLines = lineLinkCanvasContexts[canvasId];

    // Validate that the links are completed and valid
    questionData.answers.forEach((answerData, answerIndex) => {

        let sourceId = `linelink-q${questionIndex}-src${answerIndex}`;
        let targetId = `linelink-q${questionIndex}-dst${answerIndex}`;

        let found = false;
        Object.keys(drawnLines).forEach(key => {

            // We are looking for the left word
            if (drawnLines[key].sourceId == sourceId) {

                found = true;

                if (drawnLines[key].targetId == targetId)
                    validCount += 1;
                else
                    invalidCount += 1;
            }
        });

        if (!found)
            invalidCount += 1;
    });

    if (validCount == questionData.answers.length)
        return 2;
    else if (validCount > 0)
        return 1;
    else
        return 0;
}


// ----------------------------------------------------------
// Initializes line-link questions by setting up drag-and-touch
// events for interactive linking of dots.
// ----------------------------------------------------------
function initializeLineLink() {

    // Create a data context for each line-link question
    document.querySelectorAll('.lineLinkContainer').forEach(container => {
        const canvasId = container.getAttribute('data-canvas');
        lineLinkCanvasContexts[canvasId] = {};
    });

    ensureLineLinkLayoutRefresh();


    // Attach drag and touch events for left dots
    const draggableDots = document.querySelectorAll('.lineLinkLeftColumn .lineLinkDot');
    draggableDots.forEach(dot => {

        // Mouse events
        dot.addEventListener('dragstart', (event) => {

            if (done) {
                event.preventDefault();
                event.stopPropagation();
                return;
            }

            // Reset the previous dragging
            if (draggingId) {
                const dotDiv = document.getElementById(draggingId);
                dotDiv.style.backgroundColor = '#eeeeee';
            }

            var dotId = dot.id;
            draggingId = dotId;

            const dotDiv = document.getElementById(dot.id);
            dotDiv.style.backgroundColor = 'navy';
        });

        // Touch events
        dot.addEventListener('touchstart', (event) => {

            if (done) {
                event.preventDefault();
                event.stopPropagation();
                return;
            }

            // Reset the previous dragging
            if (draggingId) {
                const dotDiv = document.getElementById(draggingId);
                dotDiv.style.backgroundColor = '#eeeeee';
            }

            event.target.dataset.touchDragging = true;

            var dotId = dot.id;
            draggingId = dotId;

            const dotDiv = document.getElementById(dot.id);
            dotDiv.style.backgroundColor = 'navy';
        });
    });


    // Attach drag and touch events for right dots
    const targetDots = document.querySelectorAll('.lineLinkRightColumn .lineLinkDot');
    targetDots.forEach(target => {

        // Drag events for mouse
        target.addEventListener('dragover', (event) => {

            event.preventDefault();
        });

        target.addEventListener('drop', (event) => {

            event.preventDefault();

            if (done) {
                event.preventDefault();
                event.stopPropagation();
                return;
            }

            if (draggingId) {
                handleDrop(draggingId, target);

                const dotDiv = document.getElementById(draggingId);
                dotDiv.style.backgroundColor = '#eeeeee';
            }
        });

        // Touch events
        target.addEventListener('touchmove', (event) => {

            event.preventDefault(); // Prevent screen scrolling
        });

        target.addEventListener('touchend', (event) => {

            if (done) {
                event.preventDefault();
                event.stopPropagation();
                return;
            }

            if (draggingId) {
                handleDrop(draggingId, target);

                const dotDiv = document.getElementById(draggingId);
                dotDiv.style.backgroundColor = '#eeeeee';
            }
        });
    });


    // Handles the drop event by linking a dragged dot to a target dot, 
    // ensuring they belong to the same canvas.
    function handleDrop(draggedDotId, target) {

        const source = document.getElementById(draggedDotId);
        if (!source) return;

        // Load the canvases for the current question
        var sourceCanvasId = source.getAttribute('data-canvas');
        var targetCanvasId = target.getAttribute('data-canvas');

        if (sourceCanvasId != targetCanvasId)
            return; // The source and the destination are not from the same canvas

        const color = source.getAttribute('data-color');
        const canvasId = target.getAttribute('data-canvas');

        var sourceId = source.getAttribute('id');
        var targetId = target.getAttribute('id');

        buildLineLink(sourceId, targetId, canvasId, color);

        markAnswered(sourceCanvasId);
    }

    requestAnimationFrame(() => requestAnimationFrame(() => redrawAllLineLinkCanvases()));
}


// ----------------------------------------------------------
// Builds and manages a visual line connection between two 
// dots on a canvas, ensuring proper updates and redrawing.
// ----------------------------------------------------------
function buildLineLink(sourceId, targetId, canvasId, color) {

    const source = document.getElementById(sourceId);
    const target = document.getElementById(targetId);
    const canvas = document.getElementById(canvasId);

    // Get the canvas data context
    var drawnLines = lineLinkCanvasContexts[canvasId];

    resizeLineLinkCanvas(canvas);

    const start = getDotCenter(source, 'left', canvas);
    const end = getDotCenter(target, 'right', canvas);

    // Check if the target is already connected and remove it
    Object.keys(drawnLines).forEach(key => {
        // We clear the left link
        if (drawnLines[key].sourceId === sourceId) {
            document.getElementById(drawnLines[key].sourceId).style.borderColor = 'gray';
            document.getElementById(drawnLines[key].targetId).style.borderColor = 'gray';
        }

        // We clear the right link
        if (drawnLines[key].targetId === targetId) {
            document.getElementById(drawnLines[key].sourceId).style.borderColor = 'gray';
            document.getElementById(drawnLines[key].targetId).style.borderColor = 'gray';

            delete drawnLines[key];
        }
    });

    // Update the connections map
    drawnLines[sourceId] = { start, end, color: color, sourceId: sourceId, targetId: targetId, canvasId: canvasId };

    // Redraw all connections
    source.style.borderColor = color;
    target.style.borderColor = color;

    redrawLineLinkCanvas(canvasId);
}

// ----------------------------------------------------------
// Draws a straight line between two points on a canvas using 
// the specified color and context.
// ----------------------------------------------------------
function drawLine(start, end, color, ctx) {

    ctx.beginPath();
    ctx.moveTo(start.x, start.y);
    ctx.lineTo(end.x, end.y);
    ctx.strokeStyle = color;
    ctx.lineWidth = 2;
    ctx.stroke();
}


// ----------------------------------------------------------
// Calculates the center coordinates of a dot relative to a 
// canvas, considering its column position(left or right).
// ----------------------------------------------------------
function getDotCenter(dot, colum, canvas) {

    const rect = dot.getBoundingClientRect();
    const containerRect = canvas.parentElement.getBoundingClientRect();

    if (colum == 'left')
        return {
            x: rect.left + rect.width - 1 - containerRect.left,
            y: rect.top + rect.height / 2 - containerRect.top
        };
    else
        return {
            x: rect.left + 1 - containerRect.left,
            y: rect.top + rect.height / 2 - containerRect.top
        };
}


// ----------------------------------------------------------
// Restores and redraws line connections on canvases by 
// iterating through saved line link states.
// ----------------------------------------------------------
function restoreLineLinks(linelinks) {

    Object.keys(linelinks).forEach(line => {

        // We restore the state in the collection of canvases
        lineLinkCanvasContexts[line] = linelinks[line];

        // We redraw the lines
        let canvas = linelinks[line];

        // We replicate each line
        Object.keys(canvas).forEach(c => {

            console.log('canvas: ' + c);
            let line = canvas[c];

            console.log(JSON.stringify(line));

            buildLineLink(line.sourceId, line.targetId, line.canvasId, line.color);
        });
    });
}
