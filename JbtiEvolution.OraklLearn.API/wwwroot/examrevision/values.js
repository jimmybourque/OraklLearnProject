var collection = null;
var projects = null;
var reviewPlan = null;

// Linelink
var lineLinkCanvasContexts = {};

// Progress
var totalQuestions = 0;
var answeredCount = 0;
var draggedElement = null;

// State
var done = false;
var answeredIds = [];

var DISABLE_CLICK_THRESHOLD = 500; // in ms
var lastTouchTime = 0;
