/** Starts the application after all context scripts have loaded. */
boot();

/** Initializes the SPA, loads profiles, and renders the first view. */
async function boot() {

    bindAppEvents();
    renderLoading();

    try {
        await loadServiceVersion();
        await getAuthenticatedUser();
        await loadProfiles();

        if (state.profiles.length)
            await selectProfile(getProfileKey(state.profiles[0]));

        render();

    } catch (error) {
        render();
        toast(getOperationErrorMessage(error));
    }
}

/** Loads the non-critical service version displayed in the application sidebar. */
async function loadServiceVersion() {
    try {
        state.serviceVersion = await getServiceVersion();
    } catch {
        state.serviceVersion = "";
    }
}

/** Registers delegated UI event handlers for the SPA shell. */
function bindAppEvents() {
    window.addEventListener("resize", updateMobileOverviewMode);
    window.visualViewport?.addEventListener("resize", updateMobileOverviewMode);

    // Event delegation keeps dynamic controls working after the app rerenders sections.
    app.addEventListener("click", async (event) => {
        if (event.target.closest("[data-status-toggle]")) return;

        const unsavedAction = event.target.closest("[data-unsaved-action]");
        if (unsavedAction) {
            try {
                await handleUnsavedProfileAction(unsavedAction.dataset.unsavedAction);
            } catch (error) {
                toast(getOperationErrorMessage(error));
            }
            return;
        }

        const deleteAction = event.target.closest("[data-delete-action]");
        if (deleteAction) {
            try {
                await handleDeleteProfileAction(deleteAction.dataset.deleteAction);
            } catch (error) {
                toast(getOperationErrorMessage(error));
            }
            return;
        }

        if (event.target.matches("[data-cancel-create]")) {
            try {
                await cancelCreateProfile();
            } catch (error) {
                toast(getOperationErrorMessage(error));
            }
            return;
        }

        if (event.target.matches("[data-restore-mobile-view]")) {
            restoreMobileView();
            return;
        }

        const copyButton = event.target.closest("[data-copy-content-id]");
        if (copyButton) {
            copyContentId(copyButton.dataset.copyContentId, copyButton.dataset.copyContentLabel);
            return;
        }

        const confirmButton = event.target.closest("[data-confirm-event]");
        if (confirmButton) {
            const eventIndex = Number(confirmButton.dataset.confirmEvent);
            confirmEvent(eventIndex);
            markDirty();
            updateConfirmedEventView(eventIndex);
            return;
        }

        if (event.target.matches("[data-confirm-all-events]")) {
            confirmAllEvents();
            markDirty();
            updateConfirmedEventsView();
            return;
        }

        if (event.target.matches("[data-open-events-modal]")) {
            state.showEventsModal = true;
            state.modalSearch.events = "";
            render();
            return;
        }

        if (event.target.matches("[data-close-events-modal]")) {
            closeOverlayViews();
            return;
        }

        if (event.target.matches("[data-open-collection-modal]")) {
            state.showCollectionModal = event.target.dataset.openCollectionModal;
            state.modalSearch[state.showCollectionModal] = "";
            render();
            return;
        }

        if (event.target.matches("[data-close-collection-modal]")) {
            closeOverlayViews();
            return;
        }

        if (event.target.matches("[data-close-catalog-view]")) {
            await showUsersView();
            return;
        }

        if (event.target.matches("[data-catalog-submit]")) {
            await runCatalogSearch();
            return;
        }

        const catalogSummaryButton = event.target.closest("[data-open-catalog-summary]");
        if (catalogSummaryButton) {
            openCatalogSummary(catalogSummaryButton);
            return;
        }

        if (event.target.matches("[data-close-catalog-summary]")) {
            closeCatalogSummary();
            return;
        }

        const catalogCopyButton = event.target.closest("[data-copy-catalog-id]");
        if (catalogCopyButton) {
            await copyCatalogIdentifier(catalogCopyButton.dataset.copyCatalogId, catalogCopyButton.dataset.copyCatalogLabel);
            return;
        }

        if (event.target.matches("[data-remove-content]")) {
            const bid = event.target.dataset.removeContent;
            const removedContent = getCollectionItemByBid(bid);
            removeCollectionItem(bid);
            markDirty();
            updateCollectionItemRemovalView(bid, removedContent);
            return;
        }

        const scrollTarget = event.target.closest("[data-scroll-target]");
        if (scrollTarget) {
            scrollToSection(scrollTarget.dataset.scrollTarget);
        }
    });

    app.addEventListener("keydown", (event) => {
        if (event.key !== "Enter" && event.key !== " ") return;
        const scrollTarget = event.target.closest("[data-scroll-target]");
        if (!scrollTarget) return;
        event.preventDefault();
        scrollToSection(scrollTarget.dataset.scrollTarget);
    });

    document.addEventListener("keydown", async (event) => {
        if (event.defaultPrevented) return;

        try {
            if (event.key === "Escape") {
                await handleEscapeShortcut(event);
                return;
            }

            if (event.key === "Enter") {
                await handleEnterShortcut(event);
            }
        } catch (error) {
            toast(getOperationErrorMessage(error));
        }
    });

    app.addEventListener("input", (event) => {
        if (event.target.matches("[data-modal-search]")) {
            updateModalSearch(event.target.dataset.modalSearch, event.target.value);
            return;
        }

        if (event.target.matches("[data-toggle-collection-trace]")) {
            return;
        }

        if (event.target.matches("[data-toggle-event-trace]")) {
            return;
        }

        if (event.target.matches("[data-catalog-search]")) {
            state.catalogQuery = event.target.value;
            scheduleCatalogSearch();
            return;
        }

        if (event.target.matches("[data-catalog-language], [data-catalog-tags], [data-catalog-sort]")) {
            state.catalogLanguages = Array.from(app.querySelectorAll("[data-catalog-language]:checked")).map(node => node.value);
            state.catalogLanguage = state.catalogLanguages.join(",");
            state.catalogTags = app.querySelector("[data-catalog-tags]")?.value || "";
            state.catalogSort = app.querySelector("[data-catalog-sort]")?.value || "relevance";
            scheduleCatalogSearch();
            return;
        }

        const fieldName = event.target.name;
        if (fieldName === "credits" && state.mode === "users" && state.profile?.finance) {
            state.profile.finance.credits = Number(event.target.value || 0);
            updateCreditsJustificationVisibility();
            updateValidationErrorFor("creditsJustification");
        }

        markDirtyForUserInput(event.target);

        if (fieldName === "creditsJustification") {
            updateValidationErrorFor(fieldName);
        } else if (isNumberFieldOutsideAllowedRange(event.target)) {
            updateValidationErrorFor(fieldName);
        } else {
            clearValidationErrorFor(fieldName);
        }
    });

    app.addEventListener("change", (event) => {
        if (event.target.matches("[data-delete-acknowledged]")) {
            state.deleteAcknowledged = event.target.checked;
            const confirmButton = app.querySelector('[data-delete-action="confirm"]');
            if (confirmButton) confirmButton.disabled = !state.deleteAcknowledged;
            return;
        }

        if (event.target.matches("[data-toggle-collection-trace]")) {
            state.showCollectionTraceButtons = event.target.checked;
            writeCollectionTracePreference(state.showCollectionTraceButtons);
            updateCollectionPreferenceView();
            return;
        }

        if (event.target.matches("[data-toggle-event-trace]")) {
            state.showEventTraceButtons = event.target.checked;
            writeEventTracePreference(state.showEventTraceButtons);
            updateEventPreferenceView();
            return;
        }

        clearValidationErrorFor(event.target.name);

        if (event.target.matches("[data-event-sort]")) {
            state.eventSortMode = event.target.value;
            updateEventsListView();
            return;
        }

        if (event.target.matches("[data-catalog-filter]")) {
        if (event.target.dataset.catalogFilter === "books") {
                state.catalogFilterBooks = event.target.checked;
            } else {
                state.catalogFilterExams = event.target.checked;
            }

            ensureCatalogFilterSelection(event.target.dataset.catalogFilter);
            applyCatalogKindFilter();
            return;
        }

        if (event.target.matches("[data-catalog-language], [data-catalog-tags], [data-catalog-sort]")) {
            state.catalogLanguages = Array.from(app.querySelectorAll("[data-catalog-language]:checked")).map(node => node.value);
            state.catalogLanguage = state.catalogLanguages.join(",");
            state.catalogTags = app.querySelector("[data-catalog-tags]")?.value || "";
            state.catalogSort = app.querySelector("[data-catalog-sort]")?.value || "relevance";
            scheduleCatalogSearch();
        }

        if (event.target.matches("[data-status-toggle]")) {
            if (state.profile) state.profile.isEnabled = event.target.checked;
            markDirty();
            render();
            return;
        }

        if (event.target.name === "costingEnabled") {
            const costingOptions = app.querySelector("[data-costing-options]");
            if (costingOptions) costingOptions.hidden = !event.target.checked;
            updateCostingValidationVisibility(event.target.checked);
            markDirty();
        }

    });

    app.addEventListener("focusout", (event) => {
        if (event.target.matches("input[name], select[name], textarea[name]")) {
            updateValidationErrorFor(event.target.name);
        }
    });
}

/** Updates one event confirmation control without rebuilding the page. */
function updateConfirmedEventView(index) {
    const eventInfo = state.profile?.events?.[index];
    if (!eventInfo) return;

    if (getEventSortMode() === "dateDescUnconfirmed") {
        updateEventsListView();
        updateEventSummaryView();
        return;
    }

    app.querySelectorAll(`[data-confirm-event="${index}"]`).forEach((button) => {
        const cell = button.closest(".table-action-cell");
        const replacement = renderEventConfirmation(eventInfo, index);

        if (cell) {
            cell.replaceChildren(replacement);
        } else {
            button.replaceWith(replacement);
        }
    });

    updateEventSummaryView();
}

/** Updates all visible event confirmation controls without rebuilding the page. */
function updateConfirmedEventsView() {
    if (getEventSortMode() === "dateDescUnconfirmed") {
        updateEventsListView();
        updateEventSummaryView();
        return;
    }

    app.querySelectorAll("[data-confirm-event]").forEach((button) => {
        const index = Number(button.dataset.confirmEvent);
        const eventInfo = state.profile?.events?.[index];
        if (!eventInfo) return;

        const cell = button.closest(".table-action-cell");
        const replacement = renderEventConfirmation(eventInfo, index);

        if (cell) {
            cell.replaceChildren(replacement);
        } else {
            button.replaceWith(replacement);
        }
    });

    updateEventSummaryView();
}

/** Refreshes visible event lists without rebuilding the whole page. */
function updateEventsListView() {
    const events = state.profile?.events || [];
    const eventsSection = document.getElementById("eventsSection");
    const eventsModal = app.querySelector(".modal-backdrop[data-close-events-modal]");

    if (eventsSection) {
        eventsSection.replaceWith(renderEvents(events));
    }

    if (eventsModal && state.showEventsModal) {
        eventsModal.replaceWith(renderEventsModal(events));
        applyModalSearch("events");
    }
}

/** Refreshes event lists after changing a local event display preference. */
function updateEventPreferenceView() {
    updateEventsListView();
}

/** Refreshes event counters and aggregate buttons after an in-place event update. */
function updateEventSummaryView() {
    const events = state.profile?.events || [];
    const unconfirmedEventCount = events.filter((eventInfo) => !eventInfo.confirmedDate).length;
    const eventRibbon = app.querySelector('[data-scroll-target="eventsSection"]');

    if (eventRibbon) {
        const value = eventRibbon.querySelector("strong");
        if (value) value.textContent = formatNumber(unconfirmedEventCount);
        eventRibbon.classList.toggle("warning", unconfirmedEventCount > 0);
    }

    if (unconfirmedEventCount === 0) {
        app.querySelectorAll("[data-confirm-all-events]").forEach((button) => button.remove());
    }

    app.querySelectorAll(".event-header").forEach((header) => {
        header.classList.toggle("has-confirm-all", unconfirmedEventCount > 0);
    });
}

/** Finds one book or exam in the editable collection state. */
function getCollectionItemByBid(bid) {
    if (!state.profile || !bid) return null;
    return (state.profile.collection || []).find((content) => content.bid === bid) || null;
}

/** Updates book/exam UI after removing one collection item without rebuilding the page. */
function updateCollectionItemRemovalView(bid, removedContent) {
    updateCollectionGroupsView();
    updateOpenCollectionModalAfterRemoval(bid);
    updateCollectionSummaryView(removedContent);
}

/** Refreshes collection sections after changing a local collection display preference. */
function updateCollectionPreferenceView() {
    updateCollectionGroupsView();

    if (state.showCollectionModal) {
        const collection = state.profile?.collection || [];
        const existingModal = app.querySelector(".modal-backdrop[data-close-collection-modal]");
        if (existingModal) {
            existingModal.replaceWith(renderCollectionModal(collection, state.showCollectionModal));
            applyModalSearch(state.showCollectionModal);
        }
    }
}

/** Refreshes only the compact book and exam collection groups. */
function updateCollectionGroupsView() {
    const collection = state.profile?.collection || [];
    const books = collection.filter((content) => Number(content.kind) === 0);
    const exams = collection.filter((content) => Number(content.kind) === 1);
    const booksSection = document.getElementById("booksSection");
    const examsSection = document.getElementById("examsSection");

    if (booksSection) {
        booksSection.replaceWith(renderCollectionGroup(t("books"), books, t("noBooks"), "booksSection", "books"));
    }

    if (examsSection) {
        examsSection.replaceWith(renderCollectionGroup(t("exams"), exams, t("noExams"), "examsSection", "exams"));
    }
}

/** Removes matching rows from an open book/exam modal and reapplies the active modal search. */
function updateOpenCollectionModalAfterRemoval(bid) {
    if (!bid || !state.showCollectionModal) return;

    app.querySelectorAll("[data-remove-content]").forEach((button) => {
        if (button.dataset.removeContent === bid) button.closest("tr")?.remove();
    });

    applyModalSearch(state.showCollectionModal);
}

/** Refreshes the book and exam ribbon counters after a collection edit. */
function updateCollectionSummaryView(removedContent) {
    const collection = state.profile?.collection || [];
    const bookCount = collection.filter((content) => Number(content.kind) === 0).length;
    const examCount = collection.filter((content) => Number(content.kind) === 1).length;

    updateRibbonCount("booksSection", bookCount);
    updateRibbonCount("examsSection", examCount);

    if (removedContent && state.showCollectionModal) {
        const remainingCount = collection.filter((content) => Number(content.kind) === Number(removedContent.kind)).length;
        if (remainingCount === 0) {
            state.showCollectionModal = "";
            app.querySelector(".modal-backdrop")?.remove();
        }
    }
}

/** Updates one clickable ribbon count by its section target id. */
function updateRibbonCount(targetId, count) {
    const ribbon = app.querySelector(`[data-scroll-target="${targetId}"]`);
    const value = ribbon?.querySelector("strong");
    if (value) value.textContent = formatNumber(count);
}

/** Handles Escape as a cancel shortcut for overlays, create mode, and dirty edits. */
async function handleEscapeShortcut(event) {
    if (typeof isLockedMaintenanceModalVisible === "function" && isLockedMaintenanceModalVisible()) {
        event.preventDefault();
        hideLockedMaintenanceModal();
        return;
    }

    if (state.showEventsModal || state.showCollectionModal || state.catalogSummary || state.pendingProfileId || state.pendingSectionMode || state.pendingDeleteProfileId) {
        event.preventDefault();
        closeOverlayViews();
        return;
    }

    if (state.mode === "create") {
        event.preventDefault();
        await cancelCreateProfile();
        return;
    }

    if (state.mode === "users" && state.isDirty) {
        event.preventDefault();
        await cancelProfileChanges();
    }
}

/** Handles Enter as a confirmation shortcut for create and edit forms. */
async function handleEnterShortcut(event) {
    if (event.isComposing || event.shiftKey || event.ctrlKey || event.altKey || event.metaKey) return;

    const target = event.target;
    if (!(target instanceof HTMLElement)) return;
    if (target.closest(".modal, .left-panel, button, a, [role='button']")) return;
    if (target.matches("textarea, [contenteditable='true']")) return;

    if (state.mode === "create") {
        const form = app.querySelector(".create-view");
        if (!form?.contains(target)) return;

        event.preventDefault();
        form.requestSubmit();
        return;
    }

    if (state.mode === "users" && state.profile && target.matches("input[name], select[name]")) {
        event.preventDefault();
        await saveProfile();
    }
}

/** Restores the mobile viewport to the user list and selected-user summary. */
function restoreMobileView() {
    if (window.matchMedia("(max-width: 980px)").matches) {
        document.body.classList.add("mobile-overview-collapsed");
        document.body.classList.toggle("mobile-overview-open");
        return;
    }

    const userList = app.querySelector(".user-list");
    const rightPanel = app.querySelector(".right-panel");

    if (userList) userList.scrollTop = 0;
    if (rightPanel) {
        rightPanel.scrollTo({
            top: 0,
            behavior: "smooth"
        });
    }

    window.scrollTo({
        top: 0,
        behavior: "smooth"
    });
}

/** Uses the off-canvas user list whenever the side panel cannot stay beside the detail view. */
function updateMobileOverviewMode() {
    const usesOverlayUserList = window.matchMedia("(max-width: 980px)").matches;
    if (!usesOverlayUserList) {
        document.body.classList.remove("mobile-overview-collapsed", "mobile-overview-open");
        document.documentElement.style.removeProperty("--mobile-user-panel-height");
        return;
    }

    const wasCollapsed = document.body.classList.contains("mobile-overview-collapsed");
    const leftPanel = app.querySelector(".left-panel");
    const userPanelHeight = getMobileUserPanelHeight(leftPanel);
    document.documentElement.style.setProperty("--mobile-user-panel-height", `${Math.ceil(userPanelHeight)}px`);

    document.body.classList.add("mobile-overview-collapsed");
    if (!wasCollapsed) document.body.classList.remove("mobile-overview-open");
}

/** Calculates the mobile left panel height while reserving three visible user rows. */
function getMobileUserPanelHeight(leftPanel) {
    if (!leftPanel) return 260;

    const brand = leftPanel.querySelector(".brand");
    const nav = leftPanel.querySelector(".option-list");
    const usersBlock = leftPanel.querySelector(".users-block");
    const search = leftPanel.querySelector(".users-block > .search");
    const userList = leftPanel.querySelector(".user-list");
    const firstUserRow = leftPanel.querySelector(".user-row");
    const logout = leftPanel.querySelector(".logout-button");
    const panelStyle = getComputedStyle(leftPanel);
    const usersBlockStyle = usersBlock ? getComputedStyle(usersBlock) : null;
    const userListStyle = userList ? getComputedStyle(userList) : null;
    const panelPadding = numberFromCss(panelStyle.paddingTop) + numberFromCss(panelStyle.paddingBottom);
    const usersBlockMargin = usersBlockStyle ? numberFromCss(usersBlockStyle.marginTop) + numberFromCss(usersBlockStyle.marginBottom) : 0;
    const usersBlockGap = usersBlockStyle ? numberFromCss(usersBlockStyle.rowGap) : 0;
    const userListGap = userListStyle ? numberFromCss(userListStyle.rowGap) : 0;
    const userRowHeight = firstUserRow?.getBoundingClientRect().height || 46;
    const visibleUserRowsHeight = userList ? (userRowHeight * 3) + (userListGap * 2) : 0;

    return panelPadding +
        outerHeight(brand) +
        outerHeight(nav) +
        usersBlockMargin +
        getContentHeight(search) +
        usersBlockGap +
        visibleUserRowsHeight +
        outerHeight(logout);
}

/** Reads an element height including vertical margins. */
function outerHeight(node) {
    if (!node) return 0;

    const style = getComputedStyle(node);
    return getContentHeight(node) +
        numberFromCss(style.marginTop) +
        numberFromCss(style.marginBottom);
}

/** Reads the rendered content height for dynamic mobile layout decisions. */
function getContentHeight(node) {
    if (!node) return 0;
    return Math.max(node.scrollHeight, node.getBoundingClientRect().height);
}

/** Converts a CSS pixel value to a number. */
function numberFromCss(value) {
    const number = Number.parseFloat(value);
    return Number.isFinite(number) ? number : 0;
}
