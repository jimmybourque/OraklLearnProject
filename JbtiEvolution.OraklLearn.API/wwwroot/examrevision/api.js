let waitForSessionLocker = false;

function waitForSessionLockRelease() {
    return new Promise((resolve) => {
        const checkInterval = setInterval(() => {
            if (!waitForSessionLocker) {
                clearInterval(checkInterval);
                resolve();
            }
        }, 100); // check every 100ms
    });
}


// ----------------------------------------------------------
// Create a session for the specified project
// ----------------------------------------------------------
async function createProjectSession(projectId) {

    const invokePromise = async function (headers) {

        return await fetch(`/revisionproject/${projectId}/session`, {
            method: 'POST',
            headers: headers
        });
    };

    const okPromise = async function (response) {

        session = await response.json();

        const project = projects.items.find(project => project.id === projectId);
        if (!project) {
            console.error('internal erreur; the project-id not found from the collection');
            return;
        }

        project.sessions.push(session);
    };

    return await httpInvoke(invokePromise, okPromise, null);
}


// ----------------------------------------------------------
// Get the questions block for an existing revision session.
// ----------------------------------------------------------
async function getQuestionsBlock(projectId, sessionId) {

    const invokePromise = async function (headers) {

        return await fetch(`/revisionproject/${projectId}/session/${sessionId}`, {
            method: 'GET',
            headers: headers
        });
    };

    const okPromise = async function (response) {

        sessionItem = await response.json();

        // Adding the ended session data
        const project = projects.items.find(project => project.id === projectId);
        if (!project) {
            console.error('internal erreur; the project-id not found from the collection');
            return;
        }

        if (project.sessions[project.sessions.length - 1].id != sessionId) {
            console.error('internal erreur; the session-id not match');
            return;
        }

        project.nextBlock = {
            sessionId: sessionId,
            questionsBlock: sessionItem.questionsBlock
        };
    };

    return await httpInvoke(invokePromise, okPromise, null);
}


// ----------------------------------------------------------
// Request the next block of questions.
// ----------------------------------------------------------
async function getNextQuestionsAnswersBlock(projectId, sessionId, noAnsweredIndex) {

    // Start waiting for lock release (non-blocking).
    await waitForSessionLockRelease();
    waitForSessionLocker = true; // Flag locked

    const invokePromise = async function (headers) {

        var body = { noAnsweredIndex: noAnsweredIndex };

        return await fetch(`/revisionproject/${projectId}/session/${sessionId}/questionsanswers`, {
            method: 'POST',
            headers: headers,
            body: JSON.stringify(body)
        });
    };

    const okPromise = async function (response) {

        sessionItem = await response.json();

        // Adding the ended session data
        const project = projects.items.find(project => project.id === projectId);
        if (!project) {
            console.error('internal erreur; the project-id not found from the collection');
            return;
        }

        if (project.sessions[project.sessions.length - 1].id != sessionId) {
            console.error('internal erreur; the session-id not match');
            return;
        }

        project.nextBlock = {
            sessionId: sessionId,
            questionsBlock: sessionItem
        };
    };

    let result = await httpInvoke(invokePromise, okPromise, null);

    waitForSessionLocker = false;
    return result;
}


// ----------------------------------------------------------
// Post answered questions.
// ----------------------------------------------------------
async function setQuestionsAnswersBlock(projectId, sessionId, answers) {

    // Start waiting for lock release (non-blocking).
    await waitForSessionLockRelease();
    waitForSessionLocker = true; // Flag locked

    const invokePromise = async function (headers) {

        var body = { answers: answers };

        return await fetch(`/revisionproject/${projectId}/session/${sessionId}/answers`, {
            method: 'POST',
            headers: headers,
            body: JSON.stringify(body)
        });
    };

    let result = await httpInvoke(invokePromise, async () => { }, null);

    waitForSessionLocker = false; // Flag unlocked
    return result;
}


// ----------------------------------------------------------
// Terminate the revision session
// ----------------------------------------------------------
async function terminatedRevisionSession(projectId, sessionId) {

    const invokePromise = async function (headers) {

        return await fetch(`/revisionproject/${projectId}/session/${sessionId}`, {
            method: 'DELETE',
            headers: headers
        });
    };

    const okPromise = async function (response) {

        historyItem = await response.json();

        // Adding the ended session data
        const project = projects.items.find(project => project.id === projectId);
        if (!project) {
            console.error('internal erreur; the project-id not found from the collection');
            return;
        }

        if (project.sessions[project.sessions.length - 1].id != sessionId) {
            console.error('internal erreur; the session-id not match');
            return;
        }

        project.sessions[project.sessions.length - 1] = historyItem;
    };

    return await httpInvoke(invokePromise, okPromise, null);
}


// ----------------------------------------------------------
// Load the user's exam collection.
// ----------------------------------------------------------
async function loadExamsCollection() {

    const invokePromise = async function (headers) {

        return await fetch('/collection/exams', {
            method: 'GET',
            headers: headers
        });
    };

    const okPromise = async function (response) {
        collection = await response.json();
    };

    return await httpInvoke(invokePromise, okPromise, null);
}


// ----------------------------------------------------------
// Load the user's revision project collection.
// ----------------------------------------------------------
async function loadProjectsCollection() {

    const invokePromise = async function (headers) {

        return await fetch('/revisionproject/projects', {
            method: 'GET',
            headers: headers
        });
    };

    const okPromise = async function (response) {
        projects = await response.json();
    };

    return await httpInvoke(invokePromise, okPromise, null);
}


// ----------------------------------------------------------
// Delete a project revision from the user's collection.
// ----------------------------------------------------------
async function deleteProject(id) {

    const invokePromise = async function (headers) {

        return await fetch(`/revisionproject/${id}`, {
            method: 'DELETE',
            headers: headers
        });
    };

    const okPromise = async function (response) { };

    return await httpInvoke(invokePromise, okPromise, null);
}


// ----------------------------------------------------------
// Retrieves the user's homework, including a list of chapters to review.
// ----------------------------------------------------------
async function getReviewPlan(projectId) {

    const invokePromise = async function (headers) {

        return await fetch(`/revisionproject/${projectId}/summary`, {
            method: 'GET',
            headers: headers
        });
    };

    const okPromise = async function (response) {

        reviewPlan = await response.json();
    };

    return await httpInvoke(invokePromise, okPromise, null);
}


// ----------------------------------------------------------
// Create a new revision project.
// ----------------------------------------------------------
async function createProject(name, effortLevel, eids) {

    const invokePromise = async function (headers) {

        var body = {
            name: name,
            effortLevel: effortLevel,
            eids: eids
        };

        return await fetch('/revisionproject', {
            method: 'POST',
            headers: headers,
            body: JSON.stringify(body)
        });
    };

    const okPromise = async function (response) {
        projects = await response.json();
    };

    return await httpInvoke(invokePromise, okPromise, null);
}