// Internal values to manage the running task
var trsStateIntervalId = 0;
var trsStateIntervalApi = null;
var trsStateIntervalButtonId = null;
var trsStateTaskType = null;
var trsStateTaskName = null;

// All task types
const CONTENT_KPI_TASK_TYPE = 'content-kpi';
const CONTENT_KPI_EXAMPLES_TASK_TYPE = 'content-kpi-examples';
const CONTENT_TUNER_TASK_TYPE = 'content-tuner';
const TEXT_EXPANSION_TASK_TYPE = 'text-expansion';
const SPELLING_CHECK_TASK_TYPE = 'spelling-check';
const STRUCTURE_TEXT_TASK_TYPE = 'structure-text';
const TEXT_WRITER_TASK_TYPE = 'text-writer';


// -------------------------------------------------------
// Initiates the interval thread to monitor a task on the service side.
// -------------------------------------------------------
function runTransactionTask() {

    document.getElementById(trsStateIntervalButtonId).style.backgroundColor = '#9E5926';
    trsStateIntervalId = setInterval(() => trsStateIntervalApi(), 3000);
}


// -------------------------------------------------------
// Starts a thread to monitor a task on the service side.
// -------------------------------------------------------
function startTransactionTask(getState, buttonId, taskType, taskName = null) {

    trsStateIntervalApi = getState;
    trsStateIntervalButtonId = buttonId;
    trsStateTaskType = taskType;
    trsStateTaskName = taskName;

    runTransactionTask();
}


// -------------------------------------------------------
// Stops the interval thread that monitors a task.
// -------------------------------------------------------
function pauseTransactionTask() {

    if (trsStateIntervalId == 0)
        return;

    clearInterval(trsStateIntervalId);
    trsStateIntervalId = 0;
}


// -------------------------------------------------------
// Starts an interval thread to monitor a task, typically 
// used after calling pauseTransactionTask().
// -------------------------------------------------------
function resumeTransactionTask() {

    runTransactionTask();
}


// -------------------------------------------------------
// Stops the current task and releases all internal values.
// -------------------------------------------------------
function stopTransactionTask() {

    // If there is no task, simply exit.
    if (!book || book.taskTransactionId == null)
        return;

    pauseTransactionTask();
    document.getElementById(trsStateIntervalButtonId).style.backgroundColor = null;

    book.taskTransactionId = null;
    trsStateIntervalApi = null;
    trsStateIntervalButtonId = null;
    trsStateTaskType = null;
    trsStateTaskName = null;
}


// -------------------------------------------------------
// Displays a popup message to the user if a task is already active.
// -------------------------------------------------------
function noticeUserIfActiveTask() {

    // Retrieves the user text for the current task.
    let activeTask = trsStateTaskName;

    if (activeTask == null && trsStateTaskType == CONTENT_KPI_TASK_TYPE)
        activeTask = translationsbe['contentKpiTaskLabel'][lang];
    else if (activeTask == null && trsStateTaskType == CONTENT_KPI_EXAMPLES_TASK_TYPE)
        activeTask = translationsbe['contentKpiExamplesTaskLabel'][lang];
    else if (activeTask == null && trsStateTaskType == CONTENT_TUNER_TASK_TYPE)
        activeTask = translationsbe['contentTunerTaskLabel'][lang];
    else if (trsStateTaskType == SPELLING_CHECK_TASK_TYPE)
        activeTask = translationsbe['spellingCheckTaskLabel'][lang];
    else if (trsStateTaskType == TEXT_EXPANSION_TASK_TYPE)
        activeTask = translationsbe['textExpansionTaskLabel'][lang];
    else if (trsStateTaskType == STRUCTURE_TEXT_TASK_TYPE)
        activeTask = translationsbe['structureTextTaskLabel'][lang];
    else if (trsStateTaskType == TEXT_WRITER_TASK_TYPE)
        activeTask = translationsbe['collaborativeAiWriterTaskLabel'][lang];


    // Displays a user confirmation based on the active type if it 
    // matches the specified type.
    if (trsStateTaskType != null) {

        document.getElementById('runningTaskLine1').innerText = translationsbe['activeTaskLabel'][lang].replace("{task}", activeTask);
        document.getElementById('clickTaskIgnore').innerText = translationsbe['clickTaskIgnore'][lang];
        document.getElementById('runningTaskModalTitle').innerText = translationsbe['activeTaskTitle'][lang];
        document.getElementById('runningTaskModal').style.display = 'block';

        return true; // A task must be canceled to continue
    }

    return false; // No active task
}


// -------------------------------------------------------
// Closes the popup message informing the user that an 
// active task already exists.
// -------------------------------------------------------
function hideRunningTaskModal() {

    document.getElementById('runningTaskModal').style.display = null;
}


// -------------------------------------------------------
// Ignore the pending task transaction and enable the view 
// for the next task.
// -------------------------------------------------------
async function ignoreRunningTaskModal() {

    hideRunningTaskModal();
    stopTransactionTask();
}
