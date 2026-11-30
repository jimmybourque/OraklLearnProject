// ------------------------------------------------------------------------
// Returns the day (digit) and month (text) from a given date string in the
// specified language.
// ------------------------------------------------------------------------
function getDayAndMonth(dateString) {

    const date = new Date(dateString);

    if (isNaN(date)) {
        throw new Error('Invalid date string');
    }

    const day = date.getDate();
    const month = date.toLocaleString(lang, { month: 'long' });

    if (lang === 'fr')
        return `${day} ${month}`;

    return `${month} ${day}`;
}


// ---------------------------------------------------------
// Position the tooltip near the icon
// ---------------------------------------------------------
showHintLastTimeoutId = null;
function showHint(event, hint) {

    // Release the last hint
    if (showHintLastTimeoutId != null) {
        clearTimeout(showHintLastTimeoutId);
        showHintLastTimeoutId = null;
    }

    const tooltip = document.getElementById('tooltip');
    tooltip.classList.add('no-select');
    tooltip.innerText = hint;
    tooltip.style.display = 'block';
    tooltip.style.left = (event.clientX - tooltip.clientWidth) + 'px';
    tooltip.style.top = (event.clientY - tooltip.clientHeight) + 'px';
    tooltip.addEventListener('click', (e) => {

        const ele = tooltip;
        e.stopPropagation();
        ele.style.display = 'none';
    });

    // Plan to release the hint in few seconds
    showHintLastTimeoutId = setTimeout(function () {
        tooltip.style.display = 'none';
    }, 5000);
}


// ---------------------------------------------------------
// Add a label and a hint to display a description
// ---------------------------------------------------------
function addHeader(parent, text, hint, className) {

    const parentDiv = document.createElement('div');
    parentDiv.style.display = 'flex';
    parentDiv.style.justifyContent = 'space-between';
    parentDiv.style.alignItems = 'center';
    parentDiv.style.marginTop = '5px';
    parentDiv.style.marginLeft = '2px';

    const header = document.createElement('div');
    header.classList.add(className);
    header.classList.add('text');
    header.classList.add('no-select');
    header.innerText = text;
    parentDiv.appendChild(header);

    const img = document.createElement('img');
    img.style.paddingBottom = '5px';
    img.src = '../images/icons8/id-77-size-16-color-000000-943a879e.png';
    img.alt = 'info';
    img.style.paddingLeft = '6px';

    let eventId;
    if (getDeviceType() === 'Android' || getDeviceType() === 'iOS')
        eventId = 'pointerdown';
    else
        eventId = 'click';

    img.addEventListener(eventId, (e) => {

        lastTouchTime = Date.now();

        e.stopPropagation();

        showHint(e, hint);

    }, { passive: true });


    parentDiv.appendChild(img);
    parent.appendChild(parentDiv);
}