// ----------------------------------------------------------
// Loads the user profile
// ----------------------------------------------------------

/** Gets the version embedded in the running API assembly. */
async function getServiceVersion() {
    const response = await fetch('/api/version', {
        credentials: 'same-origin'
    });

    if (!response.ok) {
        throw new Error(`Unable to retrieve the service version: ${response.status}`);
    }

    const payload = await response.json();
    return typeof payload?.version === 'string' ? payload.version : '';
}

async function loadUserProfile() {

    const invokePromise = async function (headers) {

        return await fetch('/profile', {
            method: 'GET',
            headers: headers
        });
    };

    const okPromise = async function (response) {
        profile = await response.json();
    };

    return await httpInvoke(invokePromise, okPromise, null);
}


async function httpInvoke(invokePromise, okPromise, failurePromise) {

    try {
        var headers = {
            'Content-Type': 'application/json',
            'language': lang
        };

        var response = await invokePromise(headers);

        if (response.ok) {

            await okPromise(response);
            return true;

        } else if (response.status == '401') {

            checkAccessToken();

            if (failurePromise != null)
                await failurePromise(response);

            return false;

        } else if (response.status == '403') {

            checkAccessToken();

            return false;

        } else {

            if (failurePromise != null)
                await failurePromise(response);

            console.error(`httpError${response.status}`);
            return false;
        }
    }
    catch (error) {

        console.warn(error);

        if (failurePromise != null) {
            alert(error);
            await failurePromise();
        }

        return false;
    }
}
