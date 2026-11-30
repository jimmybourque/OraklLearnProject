var g_elements = {};

// The editable book
var book = null;
var books = null;

// The Markdown editor element
var editor = null;

var currentSectionIndex = null;
var currentChapterIndex = null;
var currentViewIsQuiz = false;

var easyMDE = null;
var easyMDEModified = false;

// Variables about external references list of chapters
var currentExtRefBurgerButton = null;
var currentExtRefBurgerMenu = null;
var isExtRefEditing = false;

// Quiz
var currentQuizQuestionBurgerButton = null;
var currentQuizQuestionBurgerMenu = null;