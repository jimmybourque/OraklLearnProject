// ----------------------------------------------------------
// Retrieve all elements with the class "text" and increase
// their size by two points.
// ----------------------------------------------------------
function increaseFontSize() {
    
    let textElements = document.querySelectorAll(".text");
    textElements.forEach(function (textElement) {
        let currentFontSize = window.getComputedStyle(textElement).fontSize;
        let newSize = parseFloat(currentFontSize) + 2;
        textElement.style.fontSize = newSize + "px";
    });
}


// ----------------------------------------------------------
// Retrieve all elements with the class "text" and decrease
// their size by two points.
// ----------------------------------------------------------
function decreaseFontSize() {
    
    let textElements = document.querySelectorAll(".text");
    textElements.forEach(function (textElement) {
        let currentFontSize = window.getComputedStyle(textElement).fontSize;
        let newSize = parseFloat(currentFontSize) - 2;
        textElement.style.fontSize = newSize + "px";
    });
}