/** Loads the profile list used by the left panel. */
async function loadProfiles() {

    const profiles = await getUserProfiles();

    state.profiles = Array.isArray(profiles)
        ? profiles.filter((profile) => Boolean(getProfileKey(profile)))
        : [];
}

/** Returns the immutable storage key used by the profile API. */
function getProfileKey(profile) {
    const tenantId = String(profile?.tenantId || "").trim();
    const objectId = String(profile?.objectId || "").trim();

    if (!isGuid(tenantId) || !isGuid(objectId))
        return "";

    // ProfileIdentity.StorageKey uses the compact GUID representation so the
    // separator remains unambiguous when the key is parsed by the API.
    return `${tenantId.replaceAll("-", "")}-${objectId.replaceAll("-", "")}`.toLowerCase();
}

/** Stores a loaded profile with its optimistic-concurrency token. */
function setLoadedProfile(loadedProfile) {
    state.profile = loadedProfile?.profile || null;
    state.profileEtag = loadedProfile?.etag || "";
    state.profileConflict = false;
    state.originalCredits = Number(state.profile?.finance?.credits || 0);
}

/** Loads and displays one user profile. */
async function selectProfile(userId) {
    state.mode = "users";
    state.selectedUserId = userId;
    setLoadedProfile(await getUserProfile(userId));
    state.showEventsModal = false;
    state.showCollectionModal = "";
    state.pendingProfileId = "";
    state.pendingSectionMode = "";
    state.pendingDeleteProfileId = "";
    resetModalSearch();
    state.isDirty = false;
    state.validationErrors = {};
    render();
}

/** Handles profile switching while protecting unsaved edits. */
async function requestProfileSelection(userId) {
    if (!userId || userId === state.selectedUserId) return;

    if (!state.isDirty) {
        await selectProfile(userId);
        return;
    }

    // Rendering the prompt recreates inputs, so copy unsaved form values into state first.
    syncEditableProfileFromForm();
    state.pendingProfileId = userId;
    state.pendingDeleteProfileId = "";
    state.showEventsModal = false;
    state.showCollectionModal = "";
    resetModalSearch();
    render();
}

/** Renders navigation and the user list panel. */
function renderLeftPanel() {
    const brand = el("div", { className: "brand" }, [
        el("a", {
            href: "https://github.com/jimmybourque/OraklLearnProject/wiki",
            target: "_blank",
            rel: "noopener noreferrer"
        }, el("img", {
            className: "brand-logo",
            src: "images/orakllearn-logo-border.png",
            alt: "OraklLearn"
        }))
    ]);
    if (state.serviceVersion) {
        brand.append(el("span", {}, `Version ${state.serviceVersion}`));
        brand.append(el("span", { className: "brand-license-notice" }, lang === "fr" ? "UTILISATION COMMERCIALE INTERDITE" : "COMMERCIAL USE PROHIBITED"));
    }

    const panel = el("aside", { className: "left-panel" }, [
        brand
    ]);

    if (state.mode === "catalog") {
        panel.append(el("nav", { className: "option-list" }, [
            navButton(t("users"), "users"),
            navButton(t("cost"), "costing")
        ]));
    } else if (state.mode === "costing") {
        panel.append(el("nav", { className: "option-list" }, [
            navButton(t("users"), "users"),
            navButton(t("catalog"), "catalog")
        ]));
    } else {
        panel.append(el("nav", { className: "option-list" }, [
            navButton(t("catalog"), "catalog"),
            navButton(t("cost"), "costing")
        ]));
    }

    if (state.mode === "users" || state.mode === "create") {
        const userList = el("div", { className: "user-list" }, renderFilteredUserRows());

        const usersBlock = el("section", { className: "users-block" }, [
            el("div", { className: "users-header" }, [
                el("h2", {}, t("users")),
                navButton(t("create"), "create", "user-create-button")
            ]),
            el("input", {
                className: "search",
                placeholder: t("search"),
                type: "search",
                value: state.query
            }),
            userList
        ]);

        usersBlock.querySelector(".search").addEventListener("input", (event) => {
            state.query = event.target.value.trim().toLowerCase();
            // Replace only the rows so the search input keeps focus while typing.
            userList.replaceChildren(...renderFilteredUserRows());
        });

        panel.append(usersBlock);
    }

    panel.append(logoutButton());

    return panel;
}

/** Creates the logout button for the current administrator session. */
function logoutButton() {
    const buttonNode = el("button", {
        className: "option-button logout-button",
        type: "button"
    }, t("logout"));

    buttonNode.addEventListener("click", redirectToLogout);
    return buttonNode;
}

/** Renders user rows that match the current search query. */
function renderFilteredUserRows() {
    return state.profiles
        .filter((profile) => !state.query || getUserSearchText(profile).includes(state.query))
        .map(renderUserRow);
}

/** Creates a left-panel navigation button. */
function navButton(label, mode, variant = "") {
    const buttonNode = el("button", {
        className: `option-button ${variant}${state.mode === mode ? " active" : ""}`.trim(),
        type: "button"
    }, label);

    buttonNode.addEventListener("click", async () => {
        try {
            if (mode === "users") {
                await showUsersView();
            }

            if (mode === "catalog") {
                await showCatalogView();
            }

            if (mode === "costing") {
                await showCostingView();
            }

            if (mode === "create") {
                await showCreateProfile();
            }
        } catch (error) {
            toast(getOperationErrorMessage(error));
        }
    });

    return buttonNode;
}

/** Returns to the selected user profile and user list. */
async function showUsersView() {
    if (requestSectionChange("users")) return;

    state.mode = "users";
    state.showEventsModal = false;
    state.showCollectionModal = "";
    state.catalogSummary = null;
    state.pendingProfileId = "";
    state.pendingSectionMode = "";
    state.pendingDeleteProfileId = "";
    resetModalSearch();

    if (!state.profile && state.selectedUserId) {
        setLoadedProfile(await getUserProfile(state.selectedUserId));
    }

    render();
}

/** Loads the system default costing form. */
async function showCostingView() {
    if (requestSectionChange("costing")) return;

    state.costing = await getDefaultCosting();
    state.mode = "costing";
    state.validationErrors = {};
    state.isDirty = false;
    state.catalogSummary = null;
    state.showEventsModal = false;
    state.showCollectionModal = "";
    state.pendingProfileId = "";
    state.pendingSectionMode = "";
    state.pendingDeleteProfileId = "";
    resetModalSearch();
    render();
}

/** Opens the create form from a clean editing state. */
async function showCreateProfile() {
    if (state.isDirty) {
        await cancelProfileChanges({ renderAfterCancel: false });
    }

    state.mode = "create";
    state.showEventsModal = false;
    state.showCollectionModal = "";
    state.pendingProfileId = "";
    state.pendingSectionMode = "";
    state.pendingDeleteProfileId = "";
    state.profileConflict = false;
    state.isDirty = false;
    state.validationErrors = {};
    resetModalSearch();
    render();
}

/** Renders one selectable user row. */
function renderUserRow(profile) {
    const row = el("button", {
        className: `user-row${getProfileKey(profile) === state.selectedUserId ? " active" : ""}`,
        type: "button"
    }, [
        el("strong", {}, getUserRowLabel(profile)),
        el("span", {}, profile.userId)
    ]);

    row.addEventListener("click", async () => {
        try {
            await requestProfileSelection(getProfileKey(profile));
            document.body.classList.remove("mobile-overview-open");
        } catch (error) {
            toast(getOperationErrorMessage(error));
        }
    });
    return row;
}

/** Renders the selected profile detail panel. */
function renderRightPanel() {
    const panel = el("section", { className: "right-panel" });

    if (state.mode === "create") {
        panel.append(renderCreateView(), mobileRestoreButton());
        return panel;
    }

    if (state.mode === "catalog") {
        panel.append(...renderCatalogView(), mobileRestoreButton());
        return panel;
    }

    if (state.mode === "costing") {
        panel.append(renderDefaultCostingView(), mobileRestoreButton());
        if (state.pendingSectionMode) {
            panel.append(renderUnsavedChangesModal());
        }
        return panel;
    }

    if (!state.profile) {
        panel.append(emptyState(t("selectUserProfile")), mobileRestoreButton());
        return panel;
    }

    const profile = state.profile;
    panel.append(
        el("div", { className: "detail-sticky" }, [
            el("div", { className: "detail-header" }, [
                el("div", {}, [
                    el("h1", {}, getUserLabel(profile)),
                    el("p", {}, profile.userId)
                ]),
                el("div", { className: "toolbar" }, [
                    saveButton(),
                    button(t("delete"), deleteProfile, "danger")
                ])
            ]),
            renderRibbon(profile),
            state.profileConflict ? renderProfileConflictNotice() : null,
        ]),
        el("div", { className: "content" }, [
            renderProfileForm(profile),
            renderFinance(profile.finance, false),
            renderCollection(profile.collection || []),
            renderEvents(profile.events || [])
        ])
    );

    if (state.showEventsModal) {
        panel.append(renderEventsModal(profile.events || []));
    }

    if (state.showCollectionModal) {
        panel.append(renderCollectionModal(profile.collection || [], state.showCollectionModal));
    }

    if (state.pendingProfileId || state.pendingSectionMode) {
        panel.append(renderUnsavedChangesModal());
    }

    if (state.pendingDeleteProfileId) {
        panel.append(renderDeleteProfileModal());
    }

    panel.append(mobileRestoreButton());

    return panel;
}

/** Renders the system default costing form. */
function renderDefaultCostingView() {
    const costing = state.costing || {};
    const finance = { costing };
    const form = el("form", { className: "create-view", noValidate: "novalidate" }, [
        el("div", { className: "detail-header" }, [
            el("div", {}, [
                el("h1", {}, t("cost")),
                el("p", {}, t("costing"))
            ]),
            el("div", { className: "toolbar" }, [
                el("button", {
                    className: `button${state.isDirty ? " save-dirty" : ""}`,
                    type: "submit",
                    "data-save-costing": "true"
                }, t("save"))
            ])
        ]),
        el("div", { className: "content" }, [
            el("section", { className: "card", id: "defaultCostingSection" }, [
                el("div", { className: "card-header" }, [
                    el("h2", {}, t("costing"))
                ]),
                el("div", { className: "card-body finance-groups" }, [
                    financeGroups.map((group) => renderFinanceGroup(group, finance, costing)),
                    renderFinanceCostingExamples(costing)
                ])
            ])
        ])
    ]);

    form.addEventListener("submit", async (event) => {
        event.preventDefault();

        try {
            await saveCosting();
        } catch (error) {
            if (isLockedMaintenanceError(error)) return;
            toast(getOperationErrorMessage(error));
        }
    });

    return form;
}

/** Validates and saves the system default costing profile. */
async function saveCosting(options = {}) {
    const { renderAfterSave = true, showToast = true } = options;
    const formData = collectFormData(document);
    if (!showValidationErrors(validateDefaultCostingForm(formData))) return false;

    state.costing = await updateDefaultCosting(readDefaultCosting(formData));
    state.isDirty = false;
    state.validationErrors = {};
    if (renderAfterSave) render();
    if (showToast) toast(t("saved"));
    return true;
}

/** Validates the system default costing values with the custom-costing rules. */
function validateDefaultCostingForm(formData) {
    const errors = {};

    costingFields.forEach((name) => {
        const error = validateCostingValue(formData.get(`costing.${name}`));
        if (error) addValidationError(errors, `costing.${name}`, error);
    });

    return errors;
}

/** Reads the system default costing DTO from form data. */
function readDefaultCosting(formData) {
    return Object.fromEntries(costingFields.map((name) => [
        name,
        Number(formData.get(`costing.${name}`) || 0)
    ]));
}

/** Renders the local browser preference that shows or hides collection trace links. */
function renderCollectionTracePreference() {
    const checkbox = el("input", {
        type: "checkbox",
        "data-toggle-collection-trace": "true",
        "aria-label": t("showTraceButtons")
    });
    checkbox.checked = Boolean(state.showCollectionTraceButtons);

    return el("label", { className: "toggle-field collection-trace-toggle" }, [
        checkbox,
        el("span", {}, t("showTraceButtons"))
    ]);
}

/** Renders the local browser preference that shows or hides event trace links. */
function renderEventTracePreference() {
    const checkbox = el("input", {
        type: "checkbox",
        "data-toggle-event-trace": "true",
        "aria-label": t("showTraceButtons")
    });
    checkbox.checked = Boolean(state.showEventTraceButtons);

    return el("label", { className: "toggle-field event-trace-toggle" }, [
        checkbox,
        el("span", {}, t("showTraceButtons"))
    ]);
}

/** Shows the stale-profile warning after an optimistic-concurrency save failure. */
function renderProfileConflictNotice() {
    return el("div", { className: "profile-conflict-notice", role: "alert" }, [
        el("p", {}, t("profileChanged")),
        button(t("refreshProfile"), refreshProfileAfterConflict)
    ]);
}

/** Builds the mobile shortcut back to the user list and selected-user summary. */
function mobileRestoreButton() {
    return el("button", {
        className: "mobile-restore-button",
        title: t("restoreOverview"),
        type: "button",
        "aria-label": t("restoreOverview"),
        "data-restore-mobile-view": "true"
    }, "↑");
}

/** Renders the fixed summary ribbon for the selected profile. */
function renderRibbon(profile) {
    const events = profile.events || [];
    const collection = profile.collection || [];
    const bookCount = collection.filter((content) => Number(content.kind) === 0).length;
    const examCount = collection.filter((content) => Number(content.kind) === 1).length;
    const unconfirmedEventCount = events.filter((event) => !event.confirmedDate).length;

    return el("div", { className: "ribbon" }, [
        statusRibbonItem(profile),
        creditsRibbonItem(profile),
        ribbonItem(t("books"), formatNumber(bookCount), "", "", "booksSection"),
        ribbonItem(t("exams"), formatNumber(examCount), "", "", "examsSection"),
        ribbonItem(t("events"), formatNumber(unconfirmedEventCount), unconfirmedEventCount ? "warning" : "", "", "eventsSection")
    ]);
}

/** Renders the active/inactive status ribbon item. */
function statusRibbonItem(profile) {
    const checkbox = el("input", {
        "aria-label": t("modifyStatus"),
        "data-status-toggle": "true",
        name: "isEnabled",
        type: "checkbox",
        value: "true"
    });
    checkbox.checked = Boolean(profile.isEnabled);

    return el("div", {
        className: `ribbon-item status-ribbon ${profile.isEnabled ? "good" : "danger"}`
    }, [
        el("span", {}, t("status")),
        el("div", { className: "status-ribbon-control" }, [
            el("strong", {}, profile.isEnabled ? t("active") : t("inactive")),
            el("label", { className: "status-switch" }, [
                checkbox,
                el("span", { className: "status-switch-track", "aria-hidden": "true" }, [
                    el("span", { className: "status-switch-thumb" })
                ])
            ])
        ])
    ]);
}

/** Renders the editable credits ribbon item. */
function creditsRibbonItem(profile) {
    const control = input("credits", profile.finance?.credits ?? 0, "0", "number", {
        min: "0",
        step: "1"
    });
    const error = state.validationErrors.credits || "";

    if (error) control.setAttribute("aria-invalid", "true");
    else control.removeAttribute("aria-invalid");

    return el("div", { className: `ribbon-item credit-ribbon${error ? " invalid" : ""}` }, [
        el("span", {}, t("credits")),
        el("div", { className: "ribbon-field", "data-field": "credits" }, [
            control,
            el("small", { className: "field-error", hidden: error ? null : "hidden" }, validationText(error))
        ])
    ]);
}

/** Renders a clickable summary ribbon item. */
function ribbonItem(label, value, variant = "", note = "", targetId = "") {
    const attributes = { className: `ribbon-item ${variant}`.trim() };

    if (targetId) {
        attributes["data-scroll-target"] = targetId;
        attributes.role = "button";
        attributes.tabindex = "0";
    }

    return el("div", attributes, [
        el("span", {}, label),
        el("strong", {}, value),
        note ? el("small", { className: "ribbon-note" }, note) : null
    ]);
}

/** Renders identity fields for an existing profile. */
function renderProfileForm(profile) {
    const form = el("form", { className: "card", id: "profileForm" }, [
        el("div", { className: "card-header" }, [
            el("h2", {}, t("userProfile"))
        ]),
        el("div", { className: "card-body form-grid" }, [
            field(t("firstName"), input("firstname", profile.firstname || "", t("firstName"), "text", {
                required: "required"
            })),
            field(t("lastName"), input("lastname", profile.lastname || "", t("lastName"), "text", {
                required: "required"
            })),
            field(t("userId"), input("userId", profile.userId || "", t("userIdPlaceholder"), "text", {
                readonly: "readonly",
                required: "required"
            })),
            renderCreditsJustificationField(profile)
        ])
    ]);

    return form;
}

/** Renders the credit justification only when the credit balance has changed. */
function renderCreditsJustificationField(profile) {
    const fieldNode = field(t("creditsJustification"), el("textarea", {
        className: "textarea credits-justification-textarea",
        maxlength: "120",
        name: "creditsJustification",
        rows: "2"
    }, profile.creditsJustification || ""), true);

    fieldNode.hidden = !isCreditValueChangedFromValue(profile.finance?.credits);
    return fieldNode;
}

/** Renders the create-profile view. */
function renderCreateView() {
    const form = el("form", { className: "create-view", noValidate: "novalidate" }, [
        el("div", { className: "detail-header" }, [
            el("div", {}, [
                el("h1", {}, t("create")),
                el("p", {}, t("userProfile"))
            ]),
            el("div", { className: "toolbar" }, [
                el("button", { className: "button", type: "submit" }, t("save")),
                el("button", {
                    className: "button ghost",
                    type: "button",
                    "data-cancel-create": "true"
                }, t("cancel"))
            ])
        ]),
        el("div", { className: "content" }, [
            el("section", { className: "card" }, [
                el("div", { className: "card-header" }, el("h2", {}, t("userProfile"))),
                el("div", { className: "card-body form-grid" }, [
                    field(t("firstName"), input("firstname", "", t("firstName"), "text", {
                        required: "required"
                    })),
                    field(t("lastName"), input("lastname", "", t("lastName"), "text", {
                        required: "required"
                    })),
                    field(t("userId"), input("userId", "", t("userIdPlaceholder"), "text", {
                        required: "required"
                    })),
                    field("Tenant ID", input("tenantId", "", "Entra tenant GUID", "text", {
                        required: "required"
                    })),
                    field("Object ID", input("objectId", "", "Entra object GUID", "text", {
                        required: "required"
                    })),
                    toggleField(t("active"), "isEnabled", true, "true")
                ])
            ]),
            renderFinance({ credits: 0, costing: null })
        ])
    ]);

    form.addEventListener("submit", async (event) => {
        event.preventDefault();
        const formData = new FormData(form);
        if (!showValidationErrors(validateForm(formData))) return;

        const profile = {
            isEnabled: formData.get("isEnabled") === "true",
            events: [],
            firstname: String(formData.get("firstname") || "").trim(),
            lastname: String(formData.get("lastname") || "").trim(),
            userId: String(formData.get("userId") || "").trim(),
            tenantId: String(formData.get("tenantId") || "").trim(),
            objectId: String(formData.get("objectId") || "").trim(),
            collection: [],
            finance: readFinance(formData)
        };

        try {
            const created = await createUserProfile(profile);

            await loadProfiles();
            await selectProfile(getProfileKey(created));
            toast(t("created"));
        } catch (error) {
            if (isLockedMaintenanceError(error)) return;
            toast(error.status === 409 ? t("userAlreadyExists") : getOperationErrorMessage(error));
        }
    });

    return form;
}

/** Cancels the create form and returns to the selected user profile. */
async function cancelCreateProfile() {
    state.mode = "users";
    state.showEventsModal = false;
    state.showCollectionModal = "";
    state.pendingProfileId = "";
    state.pendingSectionMode = "";
    state.pendingDeleteProfileId = "";
    state.validationErrors = {};
    resetModalSearch();

    if (state.profile) {
        render();
        return;
    }

    if (state.selectedUserId) {
        setLoadedProfile(await getUserProfile(state.selectedUserId));
        render();
        return;
    }

    if (state.profiles.length) {
        await selectProfile(getProfileKey(state.profiles[0]));
        return;
    }

    render();
}

/** Renders the delete confirmation dialog. */
function renderDeleteProfileModal() {
    const pendingProfile = state.profiles.find((profile) => getProfileKey(profile) === state.pendingDeleteProfileId) || state.profile;
    const userId = pendingProfile?.userId || state.pendingDeleteProfileId;
    const label = pendingProfile ? getUserLabel(pendingProfile) : userId;
    const acknowledgement = el("input", {
        type: "checkbox",
        "data-delete-acknowledged": "true"
    });
    acknowledgement.checked = state.deleteAcknowledged;

    const confirmButton = el("button", {
        className: "button danger",
        type: "button",
        "data-delete-action": "confirm"
    }, t("confirm"));
    confirmButton.disabled = !state.deleteAcknowledged;

    return el("div", { className: "modal-backdrop" }, el("section", {
        className: "modal unsaved-modal",
        role: "dialog",
        "aria-modal": "true",
        "aria-labelledby": "deleteModalTitle"
    }, [
        el("div", { className: "modal-header" }, [
            el("h2", { id: "deleteModalTitle" }, t("deleteProfileTitle"))
        ]),
        el("div", { className: "unsaved-body" }, [
            el("p", {}, t("deleteProfileConfirm", { profile: label, userId })),
            el("p", { className: "delete-retention-policy" }, t("deleteProfileRetentionPolicy")),
            el("label", { className: "delete-retention-acknowledgement" }, [
                acknowledgement,
                el("span", {}, t("deleteProfileAcknowledgement"))
            ]),
            el("div", { className: "unsaved-actions" }, [
                confirmButton,
                el("button", {
                    className: "button ghost",
                    type: "button",
                    "data-delete-action": "cancel"
                }, t("cancel"))
            ])
        ])
    ]));
}

/** Runs the selected action from the delete confirmation dialog. */
async function handleDeleteProfileAction(action) {
    if (!state.pendingDeleteProfileId) return;

    if (action === "cancel") {
        state.pendingDeleteProfileId = "";
        state.deleteAcknowledged = false;
        render();
        return;
    }

    if (action !== "confirm" || !state.deleteAcknowledged) return;

    const userId = state.pendingDeleteProfileId;

    try {
        await deleteUserProfile(userId);
    } catch (error) {
        if (isLockedMaintenanceError(error)) return;
        throw error;
    }

    state.pendingDeleteProfileId = "";
    state.deleteAcknowledged = false;
    await loadProfiles();
    state.selectedUserId = state.profiles[0] ? getProfileKey(state.profiles[0]) : "";
    setLoadedProfile(state.selectedUserId ? await getUserProfile(state.selectedUserId) : null);
    state.mode = "users";
    state.isDirty = false;
    state.validationErrors = {};
    render();
    toast(t("deleted"));
}

/** Renders the unsaved-changes confirmation dialog. */
function renderUnsavedChangesModal() {
    const pendingProfile = state.profiles.find((profile) => getProfileKey(profile) === state.pendingProfileId);
    const pendingLabel = pendingProfile ? getUserLabel(pendingProfile) : state.pendingProfileId;
    const pendingSection = state.pendingSectionMode ? getSectionLabel(state.pendingSectionMode) : "";
    const message = state.pendingSectionMode
        ? t("unsavedSectionText", { section: pendingSection })
        : t("unsavedText", { profile: pendingLabel });

    return el("div", { className: "modal-backdrop" }, el("section", {
        className: "modal unsaved-modal",
        role: "dialog",
        "aria-modal": "true",
        "aria-labelledby": "unsavedModalTitle"
    }, [
        el("div", { className: "modal-header" }, [
            el("h2", { id: "unsavedModalTitle" }, t("unsavedTitle"))
        ]),
        el("div", { className: "unsaved-body" }, [
            el("p", {}, message),
            el("div", { className: "unsaved-actions" }, [
                el("button", {
                    className: "button save-dirty",
                    type: "button",
                    "data-unsaved-action": "save"
                }, t("save")),
                el("button", {
                    className: "button ghost",
                    type: "button",
                    "data-unsaved-action": "cancel"
                }, t("cancel")),
                el("button", {
                    className: "button ghost",
                    type: "button",
                    "data-unsaved-action": "ignore"
                }, t("ignore"))
            ])
        ])
    ]));
}

/** Runs the selected action from the unsaved-changes dialog. */
async function handleUnsavedProfileAction(action) {
    if (state.pendingSectionMode) {
        await handleUnsavedSectionAction(action);
        return;
    }

    if (!state.pendingProfileId) return;

    if (action === "cancel") {
        state.pendingProfileId = "";
        render();
        return;
    }

    const nextProfileId = state.pendingProfileId;

    if (action === "ignore") {
        state.pendingProfileId = "";
        state.isDirty = false;
        await selectProfile(nextProfileId);
        return;
    }

    if (action !== "save") return;

    syncEditableProfileFromForm();
    let saved;
    try {
        saved = await saveProfile({ renderAfterSave: false, showToast: false });
    } catch (error) {
        if (isLockedMaintenanceError(error)) return;
        throw error;
    }

    if (!saved) {
        state.pendingProfileId = "";
        render();
        return;
    }

    toast(t("saved"));
    await selectProfile(nextProfileId);
}

/** Runs the selected action from a section-change prompt. */
async function handleUnsavedSectionAction(action) {
    const nextMode = state.pendingSectionMode;
    if (!nextMode) return;

    if (action === "cancel") {
        state.pendingSectionMode = "";
        render();
        return;
    }

    if (action === "ignore") {
        state.pendingSectionMode = "";
        if (state.mode === "users") {
            await cancelProfileChanges({ renderAfterCancel: false });
        } else if (state.mode === "costing") {
            state.costing = null;
            state.isDirty = false;
            state.validationErrors = {};
        }
        await navigateToSection(nextMode);
        return;
    }

    if (action !== "save") return;

    let saved = false;
    try {
        if (state.mode === "users") {
            saved = await saveProfile({ renderAfterSave: false, showToast: false });
        } else if (state.mode === "costing") {
            saved = await saveCosting({ renderAfterSave: false, showToast: false });
        }
    } catch (error) {
        if (isLockedMaintenanceError(error)) return;
        throw error;
    }

    if (!saved) {
        render();
        return;
    }

    state.pendingSectionMode = "";
    toast(t("saved"));
    await navigateToSection(nextMode);
}

/** Navigates to one of the main portal sections after a pending edit is handled. */
async function navigateToSection(mode) {
    if (mode === "users") await showUsersView();
    if (mode === "catalog") await showCatalogView();
    if (mode === "costing") await showCostingView();
}

/** Requests confirmation before leaving a section with unsaved changes. */
function requestSectionChange(nextMode) {
    if (!state.isDirty || state.mode === nextMode) return false;

    if (state.mode === "users") syncEditableProfileFromForm();
    if (state.mode === "costing") syncEditableCostingFromForm();

    state.pendingProfileId = "";
    state.pendingSectionMode = nextMode;
    state.pendingDeleteProfileId = "";
    render();
    return true;
}

/** Returns the localized name displayed by a section-change prompt. */
function getSectionLabel(mode) {
    if (mode === "users") return t("users");
    if (mode === "catalog") return t("catalog");
    if (mode === "costing") return t("cost");
    return mode;
}

/** Validates and saves the current profile. */
async function saveProfile(options = {}) {
    const { renderAfterSave = true, showToast = true } = options;
    const formData = collectFormData(document);
    const previousUserId = state.selectedUserId;
    const profile = structuredClone(state.profile);
    if (!showValidationErrors(validateForm(formData))) return false;

    profile.firstname = String(formData.get("firstname") || "").trim();
    profile.lastname = String(formData.get("lastname") || "").trim();
    profile.isEnabled = formData.get("isEnabled") === "true";
    profile.finance = readFinance(formData);
    profile.creditsJustification = String(formData.get("creditsJustification") || "").trim();

    let savedProfile;
    try {
        savedProfile = await updateUserProfile(previousUserId, profile, state.profileEtag);
    } catch (error) {
        if (error?.status === 412 || error?.status === 428) {
            state.profileConflict = true;
            state.showEventsModal = false;
            state.showCollectionModal = "";
            state.pendingProfileId = "";
            state.pendingDeleteProfileId = "";
            if (renderAfterSave) render();
            toast(getOperationErrorMessage(error));
            return false;
        }

        throw error;
    }

    const saved = savedProfile.profile;

    state.selectedUserId = getProfileKey(saved);
    setLoadedProfile(savedProfile);
    state.isDirty = false;
    await loadProfiles();
    if (renderAfterSave) render();
    if (showToast) toast(t("saved"));
    return true;
}

/** Reloads the profile after the server rejects a stale save attempt. */
async function refreshProfileAfterConflict() {
    if (!state.selectedUserId) return;
    await cancelProfileChanges();
    toast(t("profileRefreshed"));
}

/** Reloads the selected profile to discard unsaved edits. */
async function cancelProfileChanges(options = {}) {
    const { renderAfterCancel = true } = options;
    if (!state.selectedUserId) return;

    setLoadedProfile(await getUserProfile(state.selectedUserId));
    state.showEventsModal = false;
    state.showCollectionModal = "";
    state.pendingProfileId = "";
    state.pendingSectionMode = "";
    state.pendingDeleteProfileId = "";
    state.isDirty = false;
    state.validationErrors = {};
    resetModalSearch();
    if (renderAfterCancel) render();
}

/** Copies unsaved form values into the current state before rerendering. */
function syncEditableProfileFromForm() {
    if (!state.profile) return;

    const formData = collectFormData(document);
    state.profile.firstname = String(formData.get("firstname") || "").trim();
    state.profile.lastname = String(formData.get("lastname") || "").trim();
    state.profile.isEnabled = formData.get("isEnabled") === "true";
    state.profile.finance = readFinance(formData);
    state.profile.creditsJustification = String(formData.get("creditsJustification") || "").trim();
}

/** Copies unsaved default costing values into state before showing the prompt. */
function syncEditableCostingFromForm() {
    if (state.mode !== "costing") return;

    state.costing = readDefaultCosting(collectFormData(document));
}

/** Deletes the current profile after confirmation. */
async function deleteProfile() {
    if (!state.profile) return;
    state.pendingDeleteProfileId = state.selectedUserId || getProfileKey(state.profile);
    state.deleteAcknowledged = false;
    state.showEventsModal = false;
    state.showCollectionModal = "";
    state.pendingProfileId = "";
    render();
}

/** Creates the save button with dirty-state styling. */
function saveButton() {
    const node = button(t("save"), saveProfile, `save-button${state.isDirty ? " save-dirty" : ""}`);
    node.dataset.saveProfile = "true";
    return node;
}

/** Marks the profile dirty when an editable user field changes. */
function markDirtyForUserInput(control) {
    if (!control?.name) return;
    if (control.matches("[data-modal-search]")) return;

    if (state.mode === "users" && !state.profile) return;
    if (state.mode !== "users" && state.mode !== "costing") return;

    markDirty();
}

/** Marks the current editable section as having unsaved changes. */
function markDirty() {
    if (state.mode === "users" && !state.profile) return;
    if (state.mode !== "users" && state.mode !== "costing") return;
    if (state.isDirty) return;

    state.isDirty = true;
    updateSaveButtonState();
}

/** Updates save button styling to reflect dirty state. */
function updateSaveButtonState() {
    app.querySelectorAll("[data-save-profile], [data-save-costing]").forEach((node) => {
        node.classList.toggle("save-dirty", state.isDirty);
    });
}

/** Builds the compact display name used by the left-panel user list. */
function getUserRowLabel(profile) {
    const lastname = String(profile?.lastname || "").trim();
    const firstname = String(profile?.firstname || "").trim();
    return [lastname, firstname].filter(Boolean).join(" ") || String(profile?.userId || "") || t("userProfile");
}

/** Builds the display name for a user profile. */
function getUserLabel(profile) {
    const firstname = String(profile?.firstname || "").trim();
    const lastname = String(profile?.lastname || "").trim();
    const fullName = [firstname, lastname].filter(Boolean).join(" ");
    return fullName || String(profile?.userId || "") || t("userProfile");
}

/** Builds searchable text for one user profile. */
function getUserSearchText(profile) {
    return [
        profile?.firstname || "",
        profile?.lastname || "",
        profile?.userId || ""
    ].join(" ").toLowerCase();
}
