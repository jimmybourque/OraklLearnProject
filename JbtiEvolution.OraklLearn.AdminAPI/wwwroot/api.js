const apiRoutes = {
  authLogin: "/auth/login",
  authLogout: "/auth/logout",
  authMe: "/auth/me",
  version: "/api/version",
  profiles: "/api/userprofiles",
  costing: "/api/costing",
  catalogSearch: "/api/catalog/search",
  profile: userProfileApiUrl,
  traceJson: traceJsonApiUrl
};

/** Builds the encoded API endpoint for one user profile. */
function userProfileApiUrl(userId) {
  return `/api/userprofiles/${encodeURIComponent(userId)}`;
}

/** Gets the version embedded in the running AdminAPI assembly. */
async function getServiceVersion() {
  const response = await fetch(apiRoutes.version, {
    credentials: "same-origin"
  });

  if (!response.ok) {
    throw new Error(`Unable to retrieve the service version: ${response.status}`);
  }

  const payload = await response.json();
  return typeof payload?.version === "string" ? payload.version : "";
}

/** Builds the encoded API endpoint for one trace JSON file. */
function traceJsonApiUrl(traceId) {
  return `/api/userprofiles/trace/${encodeURIComponent(traceId)}.json`;
}

/** Sends a JSON REST request and returns the parsed response. */
async function apiRequest(url, options = {}) {
  const { includeHeaders = false, headers = {}, ...fetchOptions } = options;
  let response;

  try {
    response = await fetch(url, {
      ...fetchOptions,
      redirect: "manual",
      headers: {
        "Content-Type": "application/json",
        ...headers
      }
    });
  } catch (error) {
    throw apiError(error.message || t("requestFailed"), 0);
  }

  if (isAuthenticationRedirect(response) || response.status === 401) {
    redirectToLogin();
    throw apiError(`${t("requestFailed")}: ${response.status}`, response.status);
  }

  if (response.status === 403) {
    redirectToAccessDenied();
    throw apiError(`${t("requestFailed")}: ${response.status}`, response.status);
  }

  if (response.status === 423) {
    showLockedMaintenanceModal();
    throw apiError(t("maintenanceMessage"), response.status);
  }

  if (!response.ok) {
    const message = await response.text();
    throw apiError(message || `${t("requestFailed")}: ${response.status}`, response.status);
  }

  if (response.status === 204) {
    return includeHeaders ? { data: null, etag: response.headers.get("ETag") || "" } : null;
  }

  try {
    const data = await response.json();
    return includeHeaders ? { data, etag: response.headers.get("ETag") || "" } : data;
  } catch (error) {
    throw apiError(error.message || t("requestFailed"), response.status);
  }
}

/** Creates an error that keeps the HTTP response status available to callers. */
function apiError(message, status) {
  const error = new Error(message);
  error.status = status;
  error.isApiError = true;
  return error;
}

/** Gets the list of user profiles from the API. */
async function getUserProfiles() {
  return apiRequest(apiRoutes.profiles);
}

/** Gets one user profile from the API. */
async function getUserProfile(userId) {
  const response = await apiRequest(apiRoutes.profile(userId), { includeHeaders: true });
  return { profile: response.data, etag: response.etag };
}

/** Creates a user profile through the API. */
async function createUserProfile(profile) {
  return apiRequest(apiRoutes.profiles, {
    method: "POST",
    body: JSON.stringify(profile)
  });
}

/** Gets the system default costing profile from the API. */
async function getDefaultCosting() {
  return apiRequest(apiRoutes.costing);
}

/** Stores the system default costing profile through the API. */
async function updateDefaultCosting(costing) {
  return apiRequest(apiRoutes.costing, {
    method: "POST",
    body: JSON.stringify(costing)
  });
}

/** Updates one user profile through the API. */
async function updateUserProfile(previousUserId, profile, etag) {
  const response = await apiRequest(apiRoutes.profile(previousUserId), {
    method: "PUT",
    headers: etag ? { "If-Match": etag } : {},
    includeHeaders: true,
    body: JSON.stringify(profile)
  });
  return { profile: response.data, etag: response.etag };
}

/** Permanently deletes one user profile after explicit administrator acknowledgement. */
async function deleteUserProfile(userId) {
  return apiRequest(apiRoutes.profile(userId), {
    method: "DELETE",
    body: JSON.stringify({ acknowledged: true })
  });
}

/** Redirects the browser to the OpenID Connect login endpoint. */
function redirectToLogin() {
  const returnUrl = `${window.location.pathname}${window.location.search}${window.location.hash}`;
  window.location.assign(`${apiRoutes.authLogin}?returnUrl=${encodeURIComponent(returnUrl)}`);
}

/** Redirects the browser to the OpenID Connect logout endpoint. */
function redirectToLogout() {
  window.location.assign(apiRoutes.authLogout);
}

/** Gets the authenticated user session from the API. */
async function getAuthenticatedUser() {
  return apiRequest(apiRoutes.authMe);
}

/** Redirects an authenticated user without the required app role. */
function redirectToAccessDenied() {
  window.location.assign("/auth/access-denied");
}

/** Detects login challenges before fetch follows them to Microsoft and hits CORS. */
function isAuthenticationRedirect(response) {
  return response.type === "opaqueredirect"
    || (response.status >= 300 && response.status < 400);
}

/** Searches the shared catalog through the authenticated AdminAPI proxy. */
async function searchCatalog(searchRequest) {
  return apiRequest(apiRoutes.catalogSearch, {
    method: "POST",
    headers: { language: lang },
    body: JSON.stringify(searchRequest)
  });
}
