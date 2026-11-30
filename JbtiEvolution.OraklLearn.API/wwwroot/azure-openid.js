const authRoutes = {
    login: '/auth/login',
    logout: '/auth/logout',
    me: '/auth/me',
    accessDenied: '/auth/access-denied'
};

let currentAccount = null;
let accessDenied = false;
let accountLoadPromise = null;

window.addEventListener('load', function () {
    logIn();
});

async function logIn() {
    const account = await loadAccount();
    if (!account && !accessDenied) {
        redirectToLogin();
    }
}

function logOff() {
    window.location.assign(authRoutes.logout);
}

function checkAccessToken() {
    redirectToLogin();
}

function isAccessTokenExpired() {
    return false;
}

function getAccount() {
    return currentAccount || {
        name: '',
        email: ''
    };
}

async function loadAccount() {
    // Several page scripts can ask for the current session during the same load.
    // Share that request so an anonymous visitor starts one, and only one, OIDC
    // challenge after receiving the explicit 401 response from /auth/me.
    if (accountLoadPromise) {
        return accountLoadPromise;
    }

    accountLoadPromise = loadAccountCore();

    try {
        return await accountLoadPromise;
    } finally {
        accountLoadPromise = null;
    }
}

async function loadAccountCore() {
    try {
        const response = await fetch(authRoutes.me, {
            method: 'GET',
            redirect: 'manual',
            headers: {
                'Content-Type': 'application/json'
            }
        });

        if (response.status === 403) {
            accessDenied = true;
            redirectToAccessDenied();
            return null;
        }

        if (isAuthenticationRedirect(response) || response.status === 401 || !response.ok) {
            currentAccount = null;
            return null;
        }

        const user = await response.json();
        currentAccount = {
            name: user.name || user.email || '',
            email: user.email || ''
        };

        return currentAccount;
    } catch {
        currentAccount = null;
        return null;
    }
}

function redirectToLogin() {
    const returnUrl = `${window.location.pathname}${window.location.search}${window.location.hash}`;
    window.location.assign(`${authRoutes.login}?returnUrl=${encodeURIComponent(returnUrl)}`);
}

function redirectToAccessDenied() {
    window.location.assign(authRoutes.accessDenied);
}

function isAuthenticationRedirect(response) {
    return response.type === 'opaqueredirect' ||
        (response.status >= 300 && response.status < 400);
}
