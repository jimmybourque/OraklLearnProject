// ---------------------------------------------------------------------
// Initialize event handling for listening to audio files. The state of 
// the icons in the table of contents is synchronized with the icons at 
// the top of the chapter content.
// ---------------------------------------------------------------------
function initializeAudio() {

    let stopIcon = 'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAABgAAAAYCAMAAADXqc3KAAAAA3NCSVQICAjb4U/gAAAACXBIWXMAAACvAAAArwErsBW5AAAAGXRFWHRTb2Z0d2FyZQB3d3cuaW5rc2NhcGUub3Jnm+48GgAAAGlQTFRF////AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAtnayigAAACJ0Uk5TAAQFBggNFxgvMTNDTk9ZanZ9gZaZna60xMzP2+Dm8vn6/rzZ8ucAAACvSURBVCjPdZLLFoIwDEQvVQTEijwEqSBt/v8jXQCCHjO7zs1J20lgVmKrbhy7yibsFZVepr5p+kl8GW1+6kKdGQCT1cGlq1/4Id+q8sEXS71v433fuPUpQOSGLx/iwUVAGXJ+lIcSEl8DYK47UvsEKxkAR3mcPyATSzWZBUi4nxZgpoquZwUir9thPvUdY7MDIs8LAM2oA7WVern6XPWDaiR6iGrs+qD00erL8G993jIkEu2qERIAAAAAAElFTkSuQmCC';
    let blueIcon = 'data:image/png;base64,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';

    function getImgByIdPrefix(prefix) {
        const allElements = document.querySelectorAll('IMG');
        const matchedElements = [];

        allElements.forEach(el => {
            if (el.id && el.id.startsWith(prefix)) {
                matchedElements.push(el);
            }
        });

        return matchedElements;
    }

    getImgByIdPrefix('playChapterI').forEach(el => { el.src = stopIcon; });
    getImgByIdPrefix('playChapterC').forEach(el => { el.src = stopIcon; });

    let currentAudio = null;


    // Stop the current audio and reset the icon
    function stopCurrentAudio(chapter) {
        if (currentAudio) {
            currentAudio.pause();
            currentAudio.currentTime = 0;
            currentAudio = null;

            getImgByIdPrefix('playChapterI').forEach(el => { el.src = stopIcon; });
            getImgByIdPrefix('playChapterC').forEach(el => { el.src = stopIcon; });
        }

        if (chapter) {
            let audioPlayer = document.getElementById('audio-book-player');
            audioPlayer.pause();
            audioPlayer.currentTime = 0;
        }
    }

    getImgByIdPrefix('playChapter').forEach(img => {

        let audio = document.getElementById(img.getAttribute('data-dataaudio'));

        img.addEventListener('click', () => {
            if (audio.paused) {
                stopCurrentAudio(true);
                audio.play();
                img.src = blueIcon;
                currentAudio = audio;

                let img2 = document.getElementById(img.getAttribute('data-indeximg'));
                img2.src = blueIcon;

            } else {
                audio.pause();
                img.src = stopIcon;
                currentAudio = null;

                let img2 = document.getElementById(img.getAttribute('data-indeximg'));
                img2.src = stopIcon;
            }
        });

        // When the audio finishes, reset the icon to black Play
        audio.addEventListener('ended', () => {
            img.src = stopIcon;
            currentAudio = null;
        });
    });


    // If the audiobook starts, stop the chapter playback
    const audioPlayer = document.getElementById('audio-book-player');

    function onPlayAudio() {
        stopCurrentAudio(false);
    }

    if (audioPlayer)
        audioPlayer.addEventListener('play', onPlayAudio);
}


// ----------------------------------------------------------
// Handle answer selection and display whether the choice is 
// correct or invalid.
// ----------------------------------------------------------
function initializeQuestionEvents() {

    document.querySelectorAll('input[type="radio"]').forEach(input => {

        if (input.id.startsWith('quiz-section')) {
            input.addEventListener('change', function () {

                if (this.value === 'true') {
                    this.parentElement.classList.add('answer-correct');
                } else {
                    this.parentElement.classList.add('answer-incorrect');
                }
            });
        }
    });
}


// ----------------------------------------------------------
// Initialize event handling to display or hide acronyms hints
// ----------------------------------------------------------
function initializeAcronyms() {

    document.addEventListener("DOMContentLoaded", function () {
        const tooltips = document.querySelectorAll('.acronymtooltip');

        tooltips.forEach(tooltip => {
            const textElement = tooltip.querySelector('.acronymtooltiptext');

            tooltip.addEventListener('mouseover', () => {

                // Reset styles
                textElement.style.left = '50%';
                textElement.style.right = 'auto';
                textElement.style.marginLeft = '-125px';

                const rect = textElement.getBoundingClientRect();
                const windowWidth = window.innerWidth;

                // Adjust left position if overflowing the left edge
                if (rect.left < 0) {
                    textElement.style.left = '0';
                    textElement.style.marginLeft = '0';
                }

                // Adjust right position if overflowing the right edge
                if (rect.right > windowWidth) {
                    textElement.style.left = 'auto';
                    textElement.style.right = '0';
                    textElement.style.marginLeft = '0';
                }

                // Adjust bottom/top position if overflowing the top edge
                if (rect.top < 0) {
                    textElement.style.bottom = 'auto';
                    textElement.style.top = '125%'; // Flip to appear below the trigger
                }
                else {
                    textElement.style.bottom = '125%'; // Default above the trigger
                    textElement.style.top = 'auto';
                }
            });
        });
    });
}


// ----------------------------------------------------------
// Expand or collapse the visual related to the icon.
// ----------------------------------------------------------
function toggleExpand(icon) {

    const container = icon.closest('.chapter-text');
    container.classList.toggle('show');
}


// ----------------------------------------------------------
// Initialize event handling to display or hide generic hints
// ----------------------------------------------------------
function initializeHints() {

    document.querySelectorAll('.tooltip').forEach(tooltip => {
        const tooltipText = tooltip.querySelector('.tooltiptext');


        // Function to position the hint correctly.
        const positionTooltip = () => {

            // Reset positions to avoid previous interferences.
            tooltipText.style.top = '';
            tooltipText.style.bottom = '';

            const rect = tooltipText.getBoundingClientRect();
            const windowHeight = window.innerHeight;
            const windowWidth = window.innerWidth;

            // Default position below the text.
            tooltipText.style.top = '125%';

            // Adjust the position if it exceeds the bottom of the window.
            if (rect.bottom > windowHeight) {
                tooltipText.style.top = 'auto';
                tooltipText.style.bottom = '125%';
            }

            // Adjust the horizontal position if necessary.
            if (rect.right > windowWidth) {
                tooltipText.style.left = 'auto';
                tooltipText.style.right = '0';
            }
        };

        // Shows the hint when the mouse is over.
        tooltip.addEventListener('mouseenter', () => {
            tooltip.classList.add('show');
            positionTooltip();
        });

        // Shows or hides the hint when the user clicks.
        tooltip.addEventListener('click', (event) => {
            event.stopPropagation();
            tooltip.classList.toggle('show');
            positionTooltip();
        });

        // Hides the hint if the user clicks outside.
        document.addEventListener('click', (event) => {
            if (!tooltip.contains(event.target)) {
                tooltip.classList.remove('show');
            }
        });
    });
}


// ----------------------------------------------------------
// Converts a time value '00:00:00' to a string such 
// as '8 minutes'.
// ----------------------------------------------------------
function timeToString(timeString) {

    let [hours, minutes, seconds] = timeString.split(':').map(Number);

    if (seconds > 0)
        minutes += 1;

    let mintues = hours * 60 + minutes;

    if (mintues > 1)
        return minutes + ' minutes';
    else
        return minutes + ' minute';
}


// ----------------------------------------------------------
// Returns a randomized value based on the current datetime.
// The value is less than the max value.
// ----------------------------------------------------------
function getRandomValue(max) {
    const timeTick = Math.floor(Date.now() / 1000); // Gets time in seconds
    return timeTick % max;
}