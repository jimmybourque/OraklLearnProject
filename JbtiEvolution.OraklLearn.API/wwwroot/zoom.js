// ----------------------------------------------------------
// Increases the font size of all elements with the class 
// 'text' by 2 pixels and hides menus.
// ----------------------------------------------------------
function increaseFontSize() {

	if (data == null) return;

	hideMenusExam();
	
	// Retrieve all elements with the class 'text'
	let textElements = document.querySelectorAll(".text");
	textElements.forEach(function (textElement) {
		let currentFontSize = window.getComputedStyle(textElement).fontSize;
		let newSize = parseFloat(currentFontSize) + 2;
		textElement.style.fontSize = newSize + "px";
	});
}


// ----------------------------------------------------------
// Decreases the font size of all elements with the class 
// 'text' by 2 pixels and hides menus.
// ----------------------------------------------------------
function decreaseFontSize() {

	if (data == null) return;

	hideMenusExam();
	
	// Get all elements with the class 'text'"
	let textElements = document.querySelectorAll(".text");
	textElements.forEach(function (textElement) {
		let currentFontSize = window.getComputedStyle(textElement).fontSize;
		let newSize = parseFloat(currentFontSize) - 2;
		textElement.style.fontSize = newSize + "px";
	});
}