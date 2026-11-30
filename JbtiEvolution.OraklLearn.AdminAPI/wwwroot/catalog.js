let catalogSearchTimer = null;
let catalogSearchRequestId = 0;

/** Opens the shared catalog consultation view. */
async function showCatalogView() {
  if (requestSectionChange("catalog")) return;

  collapseMobileMenuForCatalog();
  state.mode = "catalog";
  state.showEventsModal = false;
  state.showCollectionModal = "";
  state.pendingProfileId = "";
  state.pendingSectionMode = "";
  state.pendingDeleteProfileId = "";
  state.catalogSummary = null;
  render();
}

/** Closes the left menu on narrow screens so Catalog can take the full viewport. */
function collapseMobileMenuForCatalog() {
  if (!window.matchMedia("(max-width: 980px)").matches) return;

  document.body.classList.add("mobile-overview-collapsed");
  document.body.classList.remove("mobile-overview-open");
}

/** Renders the catalog search view in the right panel. */
function renderCatalogView() {
  const view = [
    el("div", { className: "detail-sticky" }, [
      el("div", { className: "detail-header" }, [
      el("div", {}, [
        el("h1", {}, t("catalog")),
        el("p", {}, t("catalogDescription"))
      ]),
      el("div", { className: "toolbar catalog-toolbar" }, [
        el("span", { className: "catalog-status", "data-state": state.catalogStatusState }, state.catalogStatus || ""),
        el("button", {
          className: "button",
          type: "button",
          "data-close-catalog-view": "true",
          "aria-label": t("close"),
          title: t("close")
        }, t("close"))
      ])
    ])
  ]),
    el("div", { className: "content catalog-view" }, [
      renderCatalogSearchCard(),
      renderCatalogResults()
    ])
  ];

  if (state.catalogSummary) {
    view.push(renderCatalogSummaryModal());
  }

  return view;
}

/** Builds the search controls and content type filters. */
function renderCatalogSearchCard() {
  const searchInput = el("input", {
    autocomplete: "off",
    className: "input catalog-search-input",
    placeholder: t("catalogSearchPlaceholder"),
    type: "search",
    value: state.catalogQuery,
    "data-catalog-search": "true"
  });

  return el("section", { className: "card catalog-search-card" }, [
    el("div", { className: "card-header" }, [
      el("h2", {}, t("catalogSearchTitle")),
      el("button", {
        className: "button",
        type: "button",
        "data-catalog-submit": "true"
      }, t("search"))
    ]),
    el("div", { className: "card-body catalog-search-body" }, [
      field(t("catalogSearchLabel"), searchInput, true),
      el("details", { className: "catalog-advanced-panel" }, [
        el("summary", { className: "catalog-advanced-toggle" }, [
          el("span", {}, t("catalogAdvanced")),
          el("span", { className: "catalog-advanced-chevron", "aria-hidden": "true" }, "⌄")
        ]),
        el("div", { className: "catalog-advanced-filters" }, [
        catalogAdvancedField(t("catalogContent"), el("div", { className: "catalog-filter-group", role: "group", "aria-label": t("contentType") }, [
          catalogFilter("books", t("books"), state.catalogFilterBooks),
          catalogFilter("exams", t("exams"), state.catalogFilterExams)
        ])),
        catalogAdvancedField(t("catalogLanguage"), el("div", { className: "catalog-language-options" }, [
          catalogLanguageOption("fr", t("french"), state.catalogLanguages.includes("fr")),
          catalogLanguageOption("en", t("english"), state.catalogLanguages.includes("en"))
        ])),
        catalogAdvancedField(t("catalogTags"), el("input", { className: "input", placeholder: t("catalogTagsPlaceholder"), value: state.catalogTags, "data-catalog-tags": "true" })),
        catalogAdvancedField(t("catalogSort"), el("select", { className: "input", "data-catalog-sort": "true" }, [
          el("option", { value: "relevance" }, t("catalogSortRelevance")),
          el("option", { value: "newest" }, t("catalogSortNewest")),
          el("option", { value: "title" }, t("catalogSortTitle"))
        ]))
        ])
      ])
    ])
  ]);
}

function catalogAdvancedField(label, control) {
  return el("div", { className: "catalog-advanced-field" }, [
    el("span", {}, label),
    control
  ]);
}

function catalogLanguageOption(value, label, checked) {
  const checkbox = el("input", { type: "checkbox", value, "data-catalog-language": "true" });
  checkbox.checked = Boolean(checked);
  return el("label", { className: "catalog-language-option" }, [checkbox, el("span", {}, label)]);
}

/** Creates one catalog kind filter checkbox. */
function catalogFilter(kind, label, checked) {
  const checkbox = el("input", {
    checked: checked ? "checked" : null,
    type: "checkbox",
    value: kind,
    "data-catalog-filter": kind
  });
  checkbox.checked = Boolean(checked);

  return el("label", { className: "catalog-filter" }, [
    checkbox,
    el("span", {}, label)
  ]);
}

/** Renders the current catalog results. */
function renderCatalogResults() {
  const books = Array.isArray(state.catalogResults?.books) ? state.catalogResults.books : [];
  const exams = Array.isArray(state.catalogResults?.exams) ? state.catalogResults.exams : [];
  const mixed = getMixedCatalogResults(books, exams);

  if (!state.catalogQuery) {
    return emptyState(t("catalogPrompt"), "catalog-empty");
  }

  if (state.catalogStatusState === "loading") {
    return emptyState(t("catalogSearching"), "catalog-empty");
  }

  if (mixed.length === 0) {
    return emptyState(t("catalogEmpty"), "catalog-empty");
  }

  return el("section", { className: "catalog-results", "data-catalog-results": "true" },
    mixed.map(({ item, kind }) => renderCatalogResultItem(item, kind))
  );
}

/** Creates one catalog result card. */
function renderCatalogResultItem(item, kind) {
  const isExam = kind === "exam";
  const title = item.title || (isExam ? t("untitledExam") : t("untitledBook"));
  const identifierLabel = isExam ? "EID" : "BID";
  const identifierValue = isExam ? (item.eid || item.bid) : item.bid;
  const traceId = identifierValue || "";
  const searchText = getCatalogResultSearchText(item, kind);

  return el("article", {
    className: "catalog-result",
    "data-catalog-kind": kind,
    "data-catalog-search-text": normalizeSearch(searchText)
  }, [
    el("div", { className: "catalog-result-title-row" }, [
      el("h3", {}, [
        el("span", { className: "catalog-result-icon", "aria-hidden": "true" }, isExam ? catalogExamIcon() : catalogBookIcon()),
        title
      ]),
      identifierValue ? el("button", {
        className: "catalog-copy-id-button",
        title: t("copyContentId", { id: identifierLabel }),
        type: "button",
        "aria-label": t("copyContentId", { id: identifierLabel }),
        "data-copy-catalog-id": identifierValue,
        "data-copy-catalog-label": identifierLabel
      }, [
        el("span", { className: "catalog-copy-id-label" }, identifierLabel),
        copyIcon()
      ]) : null
    ]),
    el("p", { className: "catalog-result-meta" }, [
      isExam ? t("exam") : t("book"),
      formatCatalogDate(item.date || item.created)
    ].filter(Boolean).join(" | ")),
    Array.isArray(item.matchReasons) && item.matchReasons.length
      ? el("p", { className: "catalog-result-reasons" }, `Correspondance : ${item.matchReasons.join(", ")}`)
      : null,
    !isExam && item.summary ? el("p", { className: "catalog-result-summary" }, item.summary) : null,
    renderCatalogPrimaryActions(title, item, isExam),
    !isExam && Array.isArray(item.tags) && item.tags.length
      ? el("p", { className: "catalog-result-tags" }, item.tags.map((tag) => `#${tag}`).join(" "))
      : null,
    renderCatalogTraceAction(traceId)
  ]);
}

/** Renders inline actions shown before the keyword row. */
function renderCatalogPrimaryActions(title, item, isExam) {
  if (!isExam && item.summary) {
    return el("div", { className: "catalog-result-actions catalog-result-primary-actions" }, [
      el("button", {
      className: "catalog-summary-button",
      type: "button",
      "data-open-catalog-summary": "true",
      "data-catalog-summary-title": title,
      "data-catalog-summary-text": item.summary
      }, t("catalogShowSummary"))
    ]);
  }

  return null;
}

/** Renders the trace action on its own row below the keywords. */
function renderCatalogTraceAction(traceId) {
  if (!traceId) return null;

  return el("div", { className: "catalog-result-actions catalog-trace-row" }, [
    el("a", {
      className: "content-json-link",
      href: apiRoutes.traceJson(traceId),
      target: "_blank",
      rel: "noopener"
    }, t("trace"))
  ]);
}

/** Renders the full summary modal. */
function renderCatalogSummaryModal() {
  return el("div", {
    className: "modal-backdrop",
    "data-close-catalog-summary": "true"
  }, el("section", {
    className: "modal catalog-summary-modal",
    role: "dialog",
    "aria-modal": "true",
    "aria-labelledby": "catalogSummaryTitle"
  }, [
    el("div", { className: "catalog-summary-header" }, [
      el("span", { className: "catalog-summary-label" }, t("catalog")),
      el("h2", { id: "catalogSummaryTitle" }, state.catalogSummary.title || t("untitledBook"))
    ]),
    el("div", { className: "catalog-summary-body" }, [
      el("div", { className: "catalog-summary-content" }, [
        el("p", {}, state.catalogSummary.summary || "")
      ]),
      el("div", { className: "catalog-summary-footer" }, [
        el("button", {
          className: "button catalog-summary-ok-button",
          type: "button",
          "data-close-catalog-summary": "true"
        }, "OK")
      ])
    ])
  ]));
}

/** Schedules a catalog search after the user stops typing briefly. */
function scheduleCatalogSearch() {
  if (catalogSearchTimer) {
    window.clearTimeout(catalogSearchTimer);
    catalogSearchTimer = null;
  }

  catalogSearchRequestId += 1;
  const requestId = catalogSearchRequestId;
  const keywords = state.catalogQuery.trim();

  if (!keywords) {
    state.catalogResults = { books: [], exams: [] };
    state.catalogStatus = "";
    state.catalogStatusState = "";
    updateCatalogResultsView();
    return;
  }

  setCatalogStatus(t("catalogSearching"), "loading");
  updateCatalogResultsView();
  catalogSearchTimer = window.setTimeout(() => runCatalogSearch(requestId), 1000);
}

/** Runs the current catalog search. */
async function runCatalogSearch(requestId = ++catalogSearchRequestId) {
  if (catalogSearchTimer) {
    window.clearTimeout(catalogSearchTimer);
    catalogSearchTimer = null;
  }

  const keywords = getCatalogSearchKeywords();
  if (!keywords) {
    scheduleCatalogSearch();
    return;
  }

  setCatalogStatus(t("catalogSearching"), "loading");

  try {
    const response = await searchCatalog(buildCatalogSearchRequest(keywords));
    if (requestId !== catalogSearchRequestId) return;

    const items = Array.isArray(response?.items) ? response.items : [];
    state.catalogResults = {
      books: items.filter(item => item.kind === "book").map(item => ({ ...(item.value || item), matchReasons: item.matchReasons || [] })),
      exams: items.filter(item => item.kind === "exam").map(item => ({ ...(item.value || item), matchReasons: item.matchReasons || [] })),
      nextCursor: response?.nextCursor || null,
      approximateTotal: response?.approximateTotal || 0
    };

    state.catalogStatusState = "loaded";
    updateCatalogResultsView();
  } catch (error) {
    if (requestId !== catalogSearchRequestId) return;

    state.catalogResults = { books: [], exams: [] };
    setCatalogStatus(t("catalogFailed"), "error");
    updateCatalogResultsView(t("catalogFailed"));
  }
}

function buildCatalogSearchRequest(query) {
  const split = value => String(value || "").split(",").map(v => v.trim()).filter(Boolean);
  const kinds = [state.catalogFilterBooks ? "book" : null, state.catalogFilterExams ? "exam" : null].filter(Boolean);
  return {
    query,
    kinds,
    languages: state.catalogLanguages,
    tags: split(state.catalogTags),
    sort: state.catalogSort || "relevance"
  };
}

/** Reads the latest catalog keywords from the visible input before searching. */
function getCatalogSearchKeywords() {
  const inputNode = app.querySelector("[data-catalog-search]");
  if (inputNode) {
    state.catalogQuery = inputNode.value;
  }

  return state.catalogQuery.trim();
}

/** Updates the rendered catalog result area without rebuilding the whole shell. */
function updateCatalogResultsView(errorMessage = "") {
  const existing = app.querySelector("[data-catalog-results], .catalog-empty");
  if (!existing) return;

  if (errorMessage) {
    existing.replaceWith(emptyState(errorMessage, "catalog-empty"));
    return;
  }

  existing.replaceWith(renderCatalogResults());
  applyCatalogKindFilter();
}

/** Updates status text in state and in the current DOM. */
function setCatalogStatus(message, stateName = "") {
  state.catalogStatus = message;
  state.catalogStatusState = stateName;

  const status = app.querySelector(".catalog-status");
  if (status) {
    status.textContent = message;
    status.dataset.state = stateName;
  }
}

/** Ensures at least one content filter remains selected. */
function ensureCatalogFilterSelection(changedKind) {
  if (state.catalogFilterBooks || state.catalogFilterExams) return;

  if (changedKind === "books") {
    state.catalogFilterExams = true;
  } else {
    state.catalogFilterBooks = true;
  }

  app.querySelectorAll("[data-catalog-filter]").forEach((inputNode) => {
    inputNode.checked = inputNode.dataset.catalogFilter === "books"
      ? state.catalogFilterBooks
      : state.catalogFilterExams;
  });
}

/** Applies the selected content kind filters to the visible catalog cards. */
function applyCatalogKindFilter() {
  const results = app.querySelector("[data-catalog-results]");
  const items = Array.from(results?.querySelectorAll(".catalog-result") || []);
  const filteredEmpty = results?.querySelector("[data-catalog-filter-empty]");
  if (!items.length) {
    if (filteredEmpty) filteredEmpty.hidden = true;
    if (state.catalogQuery && state.catalogStatusState !== "loading" && state.catalogStatusState !== "error") {
      setCatalogStatus(t("catalogEmpty"), "loaded");
    }
    return;
  }

  let visibleCount = 0;

  items.forEach((item) => {
    const kind = item.dataset.catalogKind || "book";
    const isVisible = kind === "exam" ? state.catalogFilterExams : state.catalogFilterBooks;
    item.hidden = !isVisible;
    if (isVisible) visibleCount += 1;
  });

  const isFiltered = !state.catalogFilterBooks || !state.catalogFilterExams;
  const count = isFiltered ? `${visibleCount}/${items.length}` : String(items.length);
  setCatalogStatus(t("catalogResultCount", { count }), "loaded");

  if (filteredEmpty) {
    filteredEmpty.hidden = visibleCount > 0;
  } else if (results && visibleCount === 0) {
    results.appendChild(el("div", {
      className: "catalog-filter-empty",
      "data-catalog-filter-empty": "true"
    }, t("catalogEmpty")));
  }
}

/** Opens the full book summary dialog. */
function openCatalogSummary(buttonNode) {
  state.catalogSummary = {
    title: buttonNode.dataset.catalogSummaryTitle || t("untitledBook"),
    summary: buttonNode.dataset.catalogSummaryText || ""
  };
  render();
}

/** Closes the full book summary dialog. */
function closeCatalogSummary() {
  state.catalogSummary = null;
  render();
}

/** Copies a BID or EID from the catalog result list. */
async function copyCatalogIdentifier(identifier, label) {
  const value = String(identifier || "").trim();
  if (!value) return;

  try {
    if (navigator.clipboard?.writeText) {
      await navigator.clipboard.writeText(value);
    } else {
      fallbackCopyText(value);
    }

    setCatalogStatus(t("contentIdCopied", { id: label }), "loaded");
  } catch (error) {
    setCatalogStatus(t("copyFailed"), "error");
  }
}

/** Copies text through a temporary textarea for older browsers. */
function fallbackCopyText(value) {
  const textarea = el("textarea", { readonly: "readonly" }, value);
  textarea.style.position = "fixed";
  textarea.style.opacity = "0";
  document.body.append(textarea);
  textarea.select();
  document.execCommand("copy");
  textarea.remove();
}

/** Interleaves books and exams to keep both content types visible. */
function getMixedCatalogResults(books, exams) {
  const mixed = [];
  const maxLength = Math.max(books.length, exams.length);

  for (let index = 0; index < maxLength; index += 1) {
    if (books[index]) mixed.push({ item: books[index], kind: "book" });
    if (exams[index]) mixed.push({ item: exams[index], kind: "exam" });
  }

  return mixed;
}

/** Builds searchable text for one catalog result. */
function getCatalogResultSearchText(item, kind) {
  return [
    kind,
    item?.title || "",
    item?.summary || "",
    item?.bid || "",
    item?.eid || "",
    Array.isArray(item?.tags) ? item.tags.join(" ") : ""
  ].join(" ");
}

/** Formats a catalog date safely. */
function formatCatalogDate(value) {
  if (!value) return "";

  const date = new Date(value);
  if (!Number.isFinite(date.getTime())) return "";

  return new Intl.DateTimeFormat(undefined, { dateStyle: "medium" }).format(date);
}

/** Creates the book icon used by catalog cards. */
function catalogBookIcon() {
  return svg("svg", { viewBox: "0 0 24 24", "aria-hidden": "true", focusable: "false" }, [
    svg("path", { d: "M4 5.5c1.6-.8 3.4-.8 5.2 0 1 .5 1.8 1.2 2.8 2.1v11c-1-.9-1.8-1.6-2.8-2.1-1.8-.8-3.6-.8-5.2 0z" }),
    svg("path", { d: "M20 5.5c-1.6-.8-3.4-.8-5.2 0-1 .5-1.8 1.2-2.8 2.1v11c1-.9 1.8-1.6 2.8-2.1 1.8-.8 3.6-.8 5.2 0z" })
  ]);
}

/** Creates the exam icon used by catalog cards. */
function catalogExamIcon() {
  return svg("svg", { viewBox: "0 0 24 24", "aria-hidden": "true", focusable: "false" }, [
    svg("path", { d: "M7 3.5h8l3 3V20.5H7z" }),
    svg("path", { d: "M15 3.5v3h3" }),
    svg("path", { d: "M9.5 9.5h5" }),
    svg("path", { d: "M9.5 13h5" }),
    svg("path", { d: "M9.5 16.5h3" })
  ]);
}
