var g_elements = {};


// State
var lastReviewFilterMode = null;
var completionPercentage = 0;
var questionInternalIndex = 0;

var data = null; // current editing exam
var exams = null; // collection of all available exams for the user
var schemas = null; // all question types definitions
var edited = false;

// Deactivate the shuffle feature for the editor. This ensures that when 
// the user switches to the exam view, the questions and answers are 
// always displayed in the same order as in the editor view.
var suffleEnabled = false;