/** Reads a translated label and replaces named tokens. */
function t(key, tokens = {}) {
    const entry = translation[key];
    const text = entry?.[lang] || entry?.fr || entry?.en || key;
    return Object.entries(tokens).reduce(
        (translated, [name, value]) => translated.replaceAll(`{${name}}`, String(value)),
        text
    );
}

/** Translates a validation message key when one exists. */
function validationText(messageKey) {
    return messageKey ? t(messageKey) : "";
}

/** Identifies the shared maintenance lock response used by the simulator and request gate. */
function isLockedMaintenanceError(error) {
    return error?.status === 423;
}

const messages = {
    costingMaximumNumber: "validationCostingMaximumNumber",
    creditsJustificationLength: "validationCreditsJustificationLength",
    nonNegativeNumber: "validationNonNegativeNumber",
    positiveNumber: "validationPositiveNumber",
    requiredText: "validationRequiredText",
    userId: "validationUserId"
};

const maximumCostingValue = 50;

const app = document.querySelector("#app");
const lockedMaintenanceRedirectStorageKey = "orakllearn-maintenance-locked-423-redirect";
let lockedMaintenanceLastFocus = null;

/** Reads and clears the cross-page maintenance redirect marker. */
function consumeLockedMaintenanceRedirectRequest() {
    try {
        if (sessionStorage.getItem(lockedMaintenanceRedirectStorageKey) !== "1") {
            return false;
        }

        sessionStorage.removeItem(lockedMaintenanceRedirectStorageKey);
        return true;
    } catch {
        return false;
    }
}

/** Clears any pending cross-page maintenance redirect marker. */
function clearLockedMaintenanceRedirectRequest() {
    try {
        sessionStorage.removeItem(lockedMaintenanceRedirectStorageKey);
    } catch {
    }
}

/** Removes the maintenance redirect flag from the current URL after the modal is shown. */
function clearLockedMaintenanceRedirectQueryParameter() {
    try {
        const url = new URL(window.location.href);
        if (!url.searchParams.has("maintenanceLocked423")) {
            return;
        }

        url.searchParams.delete("maintenanceLocked423");
        window.history.replaceState(window.history.state, document.title, `${url.pathname}${url.search}${url.hash}`);
    } catch {
    }
}

/** Rebuilds the main application layout from the current state. */
function render() {
    document.documentElement.lang = lang;
    document.title = t("appTitle");
    document.body.classList.toggle("catalog-mode", state.mode === "catalog");
    app.innerHTML = "";
    app.append(renderLeftPanel(), renderRightPanel());
    if (typeof updateMobileOverviewMode === "function") {
        requestAnimationFrame(updateMobileOverviewMode);
    }
}

/** Displays the loading template while profiles are fetched. */
function renderLoading() {
    document.documentElement.lang = lang;
    document.title = t("appTitle");
    app.innerHTML = "";
    const fragment = document.querySelector("#loadingTemplate").content.cloneNode(true);
    const loadingText = fragment.querySelector("[data-i18n='loadingUsers']");
    if (loadingText) loadingText.textContent = t("loadingUsers");
    app.append(fragment);
    if (typeof updateMobileOverviewMode === "function") {
        requestAnimationFrame(updateMobileOverviewMode);
    }
}

/** Collects named controls into form data while preserving checkbox semantics. */
function collectFormData(root) {
    const formData = new FormData();
    root.querySelectorAll("input[name], select[name], textarea[name]").forEach((control) => {
        if (control.type === "checkbox" && !control.checked) return;
        formData.set(control.name, control.value);
    });
    return formData;
}

/** Wraps an input control with its label and validation message. */
function field(label, control, full = false) {
    const name = control.getAttribute("name");
    const error = name ? state.validationErrors[name] || "" : "";
    const errorMessage = validationText(error);

    if (error) control.setAttribute("aria-invalid", "true");
    else control.removeAttribute("aria-invalid");

    return el("label", {
        className: `form-field${full ? " full" : ""}${error ? " invalid" : ""}`,
        "data-field": name
    }, [
        el("span", {}, label),
        control,
        el("small", { className: "field-error", hidden: error ? null : "hidden" }, errorMessage)
    ]);
}

/** Creates a standard text-like input control. */
function input(name, value, placeholder = "", type = "text", attributes = {}) {
    return el("input", { className: "input", name, value, placeholder, type, ...attributes });
}

/** Creates a decimal number input for costing values. */
function decimalInput(name, value) {
    return el("input", {
        className: "input",
        max: String(maximumCostingValue),
        min: "0.01",
        name,
        step: "0.01",
        type: "number",
        value
    });
}

/** Creates a boolean select control. */
function select(name, value) {
    const node = el("select", { className: "select", name }, [
        el("option", { value: "true" }, t("active")),
        el("option", { value: "false" }, t("inactive"))
    ]);
    node.value = value;
    return node;
}

/** Creates a checkbox toggle with a visible label. */
function toggleField(label, name, checked, value = "on") {
    const checkbox = el("input", { name, type: "checkbox" });
    checkbox.checked = checked;
    checkbox.value = value;

    return el("label", { className: "toggle-field" }, [
        checkbox,
        el("span", {}, label)
    ]);
}

/** Reads form data from the current application shell. */
function getCurrentFormData() {
    return collectFormData(app);
}

/** Validates the full editable profile form. */
function validateForm(formData) {
    const errors = {};
    const firstname = String(formData.get("firstname") || "").trim();
    const lastname = String(formData.get("lastname") || "").trim();
    const userId = String(formData.get("userId") || "").trim();

    if (!firstname) {
        addValidationError(errors, "firstname", messages.requiredText);
    }

    if (!lastname) {
        addValidationError(errors, "lastname", messages.requiredText);
    }

    if (!isValidUserId(userId)) {
        addValidationError(errors, "userId", messages.userId);
    }

    if (!isNonNegativeNumber(formData.get("credits"))) {
        addValidationError(errors, "credits", messages.nonNegativeNumber);
    }

    if (isCreditValueChanged(formData) && !isValidCreditsJustification(formData.get("creditsJustification"))) {
        addValidationError(errors, "creditsJustification", messages.creditsJustificationLength);
    }

    if (formData.get("costingEnabled") === "on") {
        costingFields.forEach((name) => {
            const error = validateCostingValue(formData.get(`costing.${name}`));
            if (error) addValidationError(errors, `costing.${name}`, error);
        });
    }

    return errors;
}

/** Validates one field from the current form data. */
function validateField(fieldName, formData = getCurrentFormData()) {
    if (!fieldName) return "";

    if (fieldName === "firstname" || fieldName === "lastname") {
        return String(formData.get(fieldName) || "").trim() ? "" : messages.requiredText;
    }

    if (fieldName === "userId") {
        const userId = String(formData.get("userId") || "").trim();
        return !isValidUserId(userId) ? messages.userId : "";
    }

    if (fieldName === "credits") {
        return !isNonNegativeNumber(formData.get("credits")) ? messages.nonNegativeNumber : "";
    }

    if (fieldName === "creditsJustification") {
        return isCreditValueChanged(formData) && !isValidCreditsJustification(formData.get("creditsJustification"))
            ? messages.creditsJustificationLength
            : "";
    }

    if (fieldName.startsWith("costing.")) {
        const costingEnabled = formData.get("costingEnabled") === "on" || state.mode === "costing";
        return costingEnabled ? validateCostingValue(formData.get(fieldName)) : "";
    }

    return "";
}

/** Adds a validation message to an error collection. */
function addValidationError(errors, fieldName, message) {
    errors[fieldName] = message;
}

/** Refreshes validation state for one field. */
function updateValidationErrorFor(fieldName) {
    if (!fieldName) return;
    const message = validateField(fieldName);
    if (message) state.validationErrors[fieldName] = message;
    else delete state.validationErrors[fieldName];
    applyValidationErrors(app);
}

/** Applies validation errors and focuses the first invalid field. */
function showValidationErrors(errors) {
    state.validationErrors = errors;
    applyValidationErrors(app);

    const firstInvalidControl = app.querySelector(".form-field.invalid input, .form-field.invalid select, .form-field.invalid textarea, .ribbon-field.invalid input");
    if (firstInvalidControl) firstInvalidControl.focus();

    return Object.keys(errors).length === 0;
}

/** Synchronizes validation messages and ARIA state with the DOM. */
function applyValidationErrors(root) {
    root.querySelectorAll(".form-field[data-field], .ribbon-field[data-field]").forEach((fieldNode) => {
        const fieldName = fieldNode.dataset.field;
        const message = state.validationErrors[fieldName] || "";
        const control = fieldNode.querySelector("input, select, textarea");
        const errorNode = fieldNode.querySelector(".field-error");

        fieldNode.classList.toggle("invalid", Boolean(message));
        if (control) {
            if (message) control.setAttribute("aria-invalid", "true");
            else control.removeAttribute("aria-invalid");
        }
        if (errorNode) {
            errorNode.textContent = validationText(message);
            errorNode.hidden = !message;
        }
    });
}

/** Clears one validation error from the current state. */
function clearValidationErrorFor(fieldName) {
    if (!fieldName || !state.validationErrors[fieldName]) return;
    delete state.validationErrors[fieldName];
    applyValidationErrors(app);
}

/** Checks whether a number input contains a value outside its allowed range. */
function isNumberFieldOutsideAllowedRange(control) {
    if (!control || control.type !== "number") return false;
    if (String(control.value).trim() === "") return false;
    const number = Number(control.value);
    const minimum = Number(control.min || 0);
    const maximum = String(control.max || "").trim();
    return Number.isFinite(number) && (number < minimum || (maximum && number > Number(maximum)));
}

/** Checks whether a value is a safe email-style user id. */
function isValidUserId(value) {
    return /^[A-Za-z0-9@._+-]+$/.test(String(value || "").trim());
}

/** Checks whether a value is a canonical Entra GUID. */
function isGuid(value) {
    return /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i.test(String(value || "").trim());
}

/** Checks whether a value is a finite number greater than zero. */
function isPositiveNumber(value) {
    const number = Number(value);
    return Number.isFinite(number) && number > 0;
}

/** Returns the validation message for one custom costing value. */
function validateCostingValue(value) {
    if (!isPositiveNumber(value)) return messages.positiveNumber;
    return Number(value) > maximumCostingValue ? messages.costingMaximumNumber : "";
}

/** Checks whether a value is a finite number greater than or equal to zero. */
function isNonNegativeNumber(value) {
    const number = Number(value);
    return Number.isFinite(number) && number >= 0;
}

/** Checks whether the selected user's credit balance differs from the loaded value. */
function isCreditValueChanged(formData) {
    return isCreditValueChangedFromValue(formData.get("credits"));
}

/** Checks whether one credit value differs from the value loaded from the API. */
function isCreditValueChangedFromValue(value) {
    if (state.mode !== "users" || !state.profile) return false;

    const credits = Number(value || 0);
    return Number.isFinite(credits) && credits !== state.originalCredits;
}

/** Shows the credit justification only while the credit balance is changed. */
function updateCreditsJustificationVisibility(formData = getCurrentFormData()) {
    const fieldNode = app.querySelector('[data-field="creditsJustification"]');
    if (!fieldNode) return;

    const isVisible = isCreditValueChanged(formData);
    fieldNode.hidden = !isVisible;

    if (!isVisible) {
        delete state.validationErrors.creditsJustification;
        applyValidationErrors(app);
    }
}

/** Checks whether the credit change justification meets the server-side rule. */
function isValidCreditsJustification(value) {
    const length = String(value || "").trim().length;
    return length >= 10 && length <= 120;
}

/** Creates a button that safely runs an asynchronous action. */
function button(label, onClick, variant = "") {
    const node = el("button", { className: `button ${variant}`.trim(), type: "button" }, label);
    node.addEventListener("click", async () => {
        try {
            await onClick();
        } catch (error) {
            if (isLockedMaintenanceError(error)) return;
            toast(getOperationErrorMessage(error));
        }
    });
    return node;
}

/** Creates an icon-only button with accessible text. */
function iconButton(label, attributes = {}) {
    return el("button", {
        className: "icon-button",
        title: label,
        type: "button",
        "aria-label": label,
        ...attributes
    }, copyIcon());
}

/** Builds the copy icon SVG used for BID actions. */
function copyIcon() {
    return svg("svg", { viewBox: "0 0 24 24", "aria-hidden": "true", focusable: "false" }, [
        svg("path", { d: "M8 8h10v12H8z" }),
        svg("path", { d: "M6 16H4V4h12v2" })
    ]);
}

/** Creates a reusable empty-state block. */
function emptyState(message, variant = "") {
    return el("div", { className: `empty-state ${variant}`.trim() }, el("strong", {}, message));
}

/** Shows a temporary toast message. */
function toast(message) {
    if (!String(message || "").trim()) return;
    const node = el("div", { className: "toast" }, message);
    document.body.append(node);
    setTimeout(() => node.remove(), 2600);
}

/** Detects whether the page was loaded from the maintenance preview redirect. */
function isLockedMaintenanceRedirectRequested() {
    return consumeLockedMaintenanceRedirectRequest();
}

/** Checks whether the maintenance dialog is currently visible. */
function isLockedMaintenanceModalVisible() {
    const node = document.getElementById("lockedMaintenanceModal");
    return Boolean(node) && node.hidden !== true;
}

/** Creates the shared locked-maintenance dialog. */
function ensureLockedMaintenanceModal() {
    let node = document.getElementById("lockedMaintenanceModal");
    if (node) return node;

    const close = () => hideLockedMaintenanceModal();

    node = el("div", {
        className: "modal-backdrop maintenance-modal-backdrop",
        id: "lockedMaintenanceModal",
        hidden: "hidden"
    }, el("section", {
        className: "modal unsaved-modal maintenance-modal",
        role: "dialog",
        "aria-modal": "true",
        "aria-labelledby": "lockedMaintenanceModalTitle",
        "aria-describedby": "lockedMaintenanceModalMessage"
    }, [
        el("div", { className: "modal-header" }, el("h2", { id: "lockedMaintenanceModalTitle" }, t("maintenanceTitle"))),
        el("div", { className: "unsaved-body maintenance-modal-body" }, [
            el("p", { id: "lockedMaintenanceModalMessage" }, t("maintenanceMessage")),
            el("div", { className: "unsaved-actions" }, el("button", {
                className: "button primary",
                id: "lockedMaintenanceModalCloseButton",
                type: "button"
            }, t("maintenanceOk")))
        ])
    ]));

    node.addEventListener("click", (event) => {
        if (event.target === node) {
            close();
        }
    });

    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape" && node && !node.hidden) {
            event.preventDefault();
            close();
        }
    });

    document.body.append(node);
    node.querySelector("#lockedMaintenanceModalCloseButton")?.addEventListener("click", close);
    return node;
}

/** Displays the shared locked-maintenance dialog. */
function showLockedMaintenanceModal() {
    const node = ensureLockedMaintenanceModal();
    const title = node.querySelector("#lockedMaintenanceModalTitle");
    const message = node.querySelector("#lockedMaintenanceModalMessage");
    const closeButton = node.querySelector("#lockedMaintenanceModalCloseButton");

    if (title) title.textContent = t("maintenanceTitle");
    if (message) message.textContent = t("maintenanceMessage");
    if (closeButton) closeButton.textContent = t("maintenanceOk");

    lockedMaintenanceLastFocus = document.activeElement && typeof document.activeElement.focus === "function"
        ? document.activeElement
        : null;
    node.hidden = false;
    closeButton?.focus();
}

/** Hides the shared locked-maintenance dialog. */
function hideLockedMaintenanceModal() {
    const node = document.getElementById("lockedMaintenanceModal");
    if (!node) return;

    node.hidden = true;

    if (lockedMaintenanceLastFocus && document.contains(lockedMaintenanceLastFocus)) {
        lockedMaintenanceLastFocus.focus();
    }

    lockedMaintenanceLastFocus = null;
}

(function installLockedMaintenanceRedirectPreview() {
    if (typeof window === "undefined" || window.__lockedMaintenanceRedirectPreviewInstalled === true) {
        return;
    }

    const openPreview = () => {
        const shouldShowPreview = isLockedMaintenanceRedirectRequested();
        clearLockedMaintenanceRedirectQueryParameter();

        if (shouldShowPreview) {
            showLockedMaintenanceModal();
        }
    };

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", openPreview, { once: true });
    } else {
        openPreview();
    }

    window.__lockedMaintenanceRedirectPreviewInstalled = true;
})();

/** Converts unmanaged failures into the generic operation-failed user message. */
function getOperationErrorMessage(error) {
    if (error?.status === 423) return "";
    if (error?.status === 412) return t("profileChanged");
    if (error?.status === 428) return t("profileReloadRequired");
    if (error?.isApiError) return t("operationFailed");
    return error?.message || t("operationFailed");
}

/** Normalizes search text for case-insensitive filtering. */
function normalizeSearch(value) {
    return String(value || "").trim().toLowerCase();
}

/** Converts a date-like value into a sortable timestamp. */
function getDateTime(value) {
    const time = new Date(value).getTime();
    return Number.isFinite(time) ? time : 0;
}

/** Formats a date for display. */
function formatDate(value) {
    if (!value) return "";
    return new Intl.DateTimeFormat(undefined, {
        dateStyle: "medium",
        timeStyle: "short"
    }).format(new Date(value));
}

/** Formats a number for display. */
function formatNumber(value) {
    return new Intl.NumberFormat().format(value);
}

/** Creates an HTML element with attributes and children. */
function el(tag, attributes = {}, children = []) {
    const node = document.createElement(tag);
    Object.entries(attributes || {}).forEach(([key, value]) => {
        if (value === undefined || value === null) return;
        if (key === "className") node.className = value;
        else node.setAttribute(key, value);
    });

    const childList = Array.isArray(children) ? children : [children];
    // Flattening lets callers compose nested arrays without manual cleanup.
    childList.flat().filter((child) => child !== null && child !== undefined).forEach((child) => {
        node.append(child instanceof Node ? child : document.createTextNode(String(child)));
    });

    return node;
}

/** Creates an SVG element with attributes and children. */
function svg(tag, attributes = {}, children = []) {
    const node = document.createElementNS("http://www.w3.org/2000/svg", tag);
    Object.entries(attributes || {}).forEach(([key, value]) => {
        if (value === undefined || value === null) return;
        if (key === "className") node.setAttribute("class", value);
        else node.setAttribute(key, value);
    });

    const childList = Array.isArray(children) ? children : [children];
    childList.flat().filter((child) => child !== null && child !== undefined).forEach((child) => {
        node.append(child instanceof Node ? child : document.createTextNode(String(child)));
    });

    return node;
}

/** Creates the shared incremental search input for modal lists. */
function renderModalSearch(scope) {
    return el("input", {
        className: "search modal-search",
        placeholder: t("search"),
        type: "search",
        value: state.modalSearch[scope] || "",
        "data-modal-search": scope
    });
}

/** Creates the shared empty search result message. */
function renderSearchEmpty(scope, message, isVisible) {
    return el("div", {
        className: "empty-state search-empty",
        "data-search-empty": scope,
        hidden: isVisible ? null : "hidden"
    }, el("strong", {}, message));
}

/** Builds data attributes used by modal incremental search. */
function searchRowAttributes(scope, searchText) {
    if (!scope) return {};

    const normalizedText = normalizeSearch(searchText);
    const query = state.modalSearch[scope] || "";

    return {
        "data-search-row": scope,
        "data-search-text": normalizedText,
        hidden: query && !normalizedText.includes(query) ? "hidden" : null
    };
}

/** Stores a modal search query and reapplies filtering. */
function updateModalSearch(scope, value) {
    if (!scope) return;

    state.modalSearch[scope] = normalizeSearch(value);
    applyModalSearch(scope);
}

/** Shows and hides modal rows according to the current search query. */
function applyModalSearch(scope) {
    const query = state.modalSearch[scope] || "";
    let visibleCount = 0;

    app.querySelectorAll(`[data-search-row="${scope}"]`).forEach((row) => {
        const isVisible = !query || row.dataset.searchText.includes(query);
        row.hidden = !isVisible;
        if (isVisible) visibleCount += 1;
    });

    app.querySelectorAll(`[data-search-empty="${scope}"]`).forEach((node) => {
        node.hidden = visibleCount > 0;
    });
}

/** Counts items visible for an initial modal search state. */
function countVisibleBySearch(items, scope, getSearchText) {
    const query = state.modalSearch[scope] || "";
    if (!query) return items.length;
    return items.filter((item) => normalizeSearch(getSearchText(item)).includes(query)).length;
}

/** Clears all modal search queries. */
function resetModalSearch() {
    state.modalSearch.books = "";
    state.modalSearch.exams = "";
    state.modalSearch.events = "";
}

/** Closes modals and pending profile-change prompts. */
function closeOverlayViews() {
    state.showEventsModal = false;
    state.showCollectionModal = "";
    state.catalogSummary = null;
    state.pendingProfileId = "";
    state.pendingSectionMode = "";
    state.pendingDeleteProfileId = "";
    state.deleteAcknowledged = false;
    render();
}

/** Scrolls the right panel to a target section. */
function scrollToSection(targetId) {
    const target = document.getElementById(targetId);
    if (!target) return;

    target.scrollIntoView({
        behavior: "smooth",
        block: "start"
    });
}
