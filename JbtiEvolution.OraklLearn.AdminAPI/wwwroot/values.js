var lang = "fr";

function getRequestedLanguage() {
    const requestedLanguage = new URLSearchParams(window.location.search).get("lang")?.toLowerCase();
    return requestedLanguage === "en" || requestedLanguage === "fr" ? requestedLanguage : lang;
}

// This runs before common.js and render.js are loaded, so no UI is rendered
// with the fallback language when an explicit URL language is supplied.
lang = getRequestedLanguage();
window.lang = lang;
window.translation = translation;

const collectionTracePreferenceKey = "orakllearn-admin-show-collection-trace";
const eventTracePreferenceKey = "orakllearn-admin-show-event-trace";

/** Reads the local browser preference for collection trace links. */
function readCollectionTracePreference() {
    try {
        const saved = window.localStorage?.getItem(collectionTracePreferenceKey);
        return saved === null ? true : saved === "true";
    } catch {
        return true;
    }
}

/** Persists the local browser preference for collection trace links. */
function writeCollectionTracePreference(isEnabled) {
    try {
        window.localStorage?.setItem(collectionTracePreferenceKey, String(Boolean(isEnabled)));
    } catch {
        // Ignore storage failures and keep the in-memory preference.
    }
}

/** Reads the local browser preference for event trace links. */
function readEventTracePreference() {
    try {
        const saved = window.localStorage?.getItem(eventTracePreferenceKey);
        return saved === null ? true : saved === "true";
    } catch {
        return true;
    }
}

/** Persists the local browser preference for event trace links. */
function writeEventTracePreference(isEnabled) {
    try {
        window.localStorage?.setItem(eventTracePreferenceKey, String(Boolean(isEnabled)));
    } catch {
        // Ignore storage failures and keep the in-memory preference.
    }
}


const state = {
    serviceVersion: "",
    profiles: [],
    selectedUserId: "",
    profile: null,
    profileEtag: "",
    profileConflict: false,
    originalCredits: 0,
    costing: null,
    query: "",
    mode: "users",
    catalogQuery: "",
    catalogResults: { books: [], exams: [] },
    catalogStatus: "",
    catalogStatusState: "",
    catalogFilterBooks: true,
    catalogFilterExams: true,
    catalogLanguage: "",
    catalogLanguages: [],
    catalogTags: "",
    catalogSort: "relevance",
    catalogSummary: null,
    showEventsModal: false,
    showCollectionModal: "",
    showCollectionTraceButtons: readCollectionTracePreference(),
    showEventTraceButtons: readEventTracePreference(),
    eventSortMode: "dateDesc",
    modalSearch: {
        books: "",
        exams: "",
        events: ""
    },
    pendingProfileId: "",
    pendingSectionMode: "",
    pendingDeleteProfileId: "",
    deleteAcknowledged: false,
    isDirty: false,
    validationErrors: {}
};
