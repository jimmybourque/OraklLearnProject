/** Renders the profile book and exam collection section. */
function renderCollection(collection) {
  const books = collection.filter((content) => Number(content.kind) === 0);
  const exams = collection.filter((content) => Number(content.kind) === 1);

  return el("section", { className: "card" }, [
    el("div", { className: "card-header" }, [
      el("h2", {}, t("collection")),
      renderCollectionTracePreference()
    ]),
    el("div", { className: "collection-sections" }, [
      renderCollectionGroup(t("books"), books, t("noBooks"), "booksSection", "books"),
      renderCollectionGroup(t("exams"), exams, t("noExams"), "examsSection", "exams")
    ])
  ]);
}

/** Renders one compact collection group. */
function renderCollectionGroup(title, items, emptyMessage, id = "", scope = "") {
  const visibleItems = items.slice(0, 3);

  return el("section", { className: "collection-group", id }, [
    el("div", { className: "collection-group-header" }, [
      el("h3", {}, title),
      items.length ? openCollectionModalButton(scope, title) : null
    ]),
    visibleItems.length ? renderCollectionTable(visibleItems) : emptyState(emptyMessage, "collection-empty")
  ]);
}

/** Creates the button that opens a full collection list. */
function openCollectionModalButton(scope, title) {
  return el("button", {
    className: "button ghost collection-more",
    type: "button",
    title: scope === "books" ? t("showAllBooks") : t("showAllExams"),
    "aria-label": scope === "books" ? t("showAllBooks") : t("showAllExams"),
    "data-open-collection-modal": scope
  }, t("all"));
}

/** Renders the full searchable book or exam modal. */
function renderCollectionModal(collection, scope) {
  const isBooks = scope === "books";
  const items = collection.filter((content) => Number(content.kind) === (isBooks ? 0 : 1));
  const title = isBooks ? t("books") : t("exams");
  const emptyMessage = isBooks ? t("noBooks") : t("noExams");
  const visibleCount = countVisibleBySearch(items, scope, getCollectionSearchText);

  return el("div", {
    className: "modal-backdrop",
    "data-close-collection-modal": "true"
  }, el("section", {
    className: "modal",
    role: "dialog",
    "aria-modal": "true",
    "aria-labelledby": `${scope}ModalTitle`
  }, [
    el("div", { className: "modal-header" }, [
      el("h2", { id: `${scope}ModalTitle` }, title),
      el("button", {
        className: "button ghost",
        type: "button",
        "data-close-collection-modal": "true"
      }, t("close"))
    ]),
    el("div", { className: "modal-body" }, [
      renderModalSearch(scope),
      items.length ? renderCollectionTable(items, scope) : null,
      renderSearchEmpty(scope, items.length ? t("noSearchResults") : emptyMessage, visibleCount === 0)
    ])
  ]));
}

/** Renders collection rows for books or exams. */
function renderCollectionTable(items, searchScope = "") {
  const headings = [t("title"), t("createdDate")];
  if (state.showCollectionTraceButtons) headings.push(t("trace"));
  headings.push("");

  return el("div", { className: "table-wrap" }, el("table", {}, [
    el("thead", {}, el("tr", {}, headings.map((text) => el("th", {}, text)))),
    el("tbody", {}, items.map((content) => {
      const identifierLabel = getContentIdentifierLabel(content);
      const identifierValue = getContentIdentifierValue(content);
      const traceCell = state.showCollectionTraceButtons ? el("td", {
        className: "collection-trace-cell",
        "data-cell-label": t("trace")
      }, renderTraceLink(getContentTraceId(content))) : null;

      return el("tr", searchRowAttributes(searchScope, getCollectionSearchText(content)), [
        el("td", { "data-cell-label": t("title") }, [
          el("strong", { className: "collection-title" }, content.title),
          el("span", { className: "collection-bid-row" }, [
            el("span", { className: "collection-bid-label" }, identifierLabel),
            el("span", { className: "collection-bid" }, identifierValue),
            iconButton(t("copyContentId", { id: identifierLabel }), {
              "data-copy-content-id": identifierValue,
              "data-copy-content-label": identifierLabel
            })
          ])
        ]),
        el("td", { "data-cell-label": t("createdDate") }, formatDate(content.created)),
        traceCell,
        el("td", {
          className: "table-action-cell",
          "data-cell-label": ""
        }, el("button", {
          className: "button ghost collection-remove",
          type: "button",
          "data-remove-content": content.bid
        }, t("remove")))
      ]);
    }))
  ]));
}

/** Removes one content item from the current profile collection. */
function removeCollectionItem(bid) {
  if (!state.profile || !bid) return;
  state.profile.collection = (state.profile.collection || []).filter((content) => content.bid !== bid);
}

/** Copies a book or exam identifier to the clipboard. */
async function copyContentId(identifier, label = "BID") {
  const value = String(identifier || "").trim();
  if (!value) return;

  try {
    const clipboard = window.navigator?.clipboard;
    if (clipboard?.writeText) {
      await clipboard.writeText(value);
    } else {
      fallbackCopyText(value);
    }
    toast(t("contentIdCopied", { id: label }));
  } catch {
    try {
      fallbackCopyText(value);
      toast(t("contentIdCopied", { id: label }));
    } catch {
      toast(t("copyFailed"));
    }
  }
}

/** Copies text using a temporary textarea when Clipboard API is unavailable. */
function fallbackCopyText(text) {
  const textArea = document.createElement("textarea");
  textArea.value = text;
  textArea.setAttribute("readonly", "");
  textArea.style.position = "fixed";
  textArea.style.top = "-9999px";
  textArea.style.left = "-9999px";
  textArea.style.opacity = "0";
  document.body.append(textArea);
  try {
    textArea.focus({ preventScroll: true });
    textArea.select();
    textArea.setSelectionRange(0, text.length);
    if (typeof document.execCommand !== "function") throw new Error("Copy command unavailable");
    const copied = document.execCommand("copy");
    if (!copied) throw new Error("Copy failed");
  } finally {
    textArea.remove();
  }
}

/** Renders the compact events section. */
function renderEvents(events) {
  const sortedEvents = getSortedEventEntries(events);
  const visibleEvents = sortedEvents.slice(0, 3);
  const hasUnconfirmed = hasUnconfirmedEvents(events);

  return el("section", { className: "card", id: "eventsSection" }, [
    el("div", { className: `card-header event-header${hasUnconfirmed ? " has-confirm-all" : ""}` }, [
      el("h2", {}, t("events")),
      renderEventTracePreference(),
      hasUnconfirmed ? confirmAllEventsButton() : null,
      renderEventSortControl("compact"),
      events.length > 3 ? el("button", {
        className: "button ghost event-more",
        type: "button",
        title: t("showAllEvents"),
        "aria-label": t("showAllEvents"),
        "data-open-events-modal": "true"
      }, t("all")) : null
    ]),
    visibleEvents.length
      ? renderEventsTable(visibleEvents)
      : emptyState(t("noEvents"), "collection-empty")
  ]);
}

/** Renders the full searchable events modal. */
function renderEventsModal(events) {
  const sortedEvents = getSortedEventEntries(events);
  const visibleCount = countVisibleBySearch(sortedEvents, "events", getEventEntrySearchText);
  const hasUnconfirmed = hasUnconfirmedEvents(events);

  return el("div", {
    className: "modal-backdrop",
    "data-close-events-modal": "true"
  }, el("section", {
    className: "modal",
    role: "dialog",
    "aria-modal": "true",
    "aria-labelledby": "eventsModalTitle"
  }, [
    el("div", { className: `modal-header event-header${hasUnconfirmed ? " has-confirm-all" : ""}` }, [
      el("h2", { id: "eventsModalTitle" }, t("events")),
      renderEventTracePreference(),
      hasUnconfirmed ? confirmAllEventsButton() : null,
      renderEventSortControl("modal"),
      el("button", {
        className: "button ghost",
        type: "button",
        "data-close-events-modal": "true"
      }, t("close"))
    ]),
    el("div", { className: "modal-body" }, [
      renderModalSearch("events"),
      sortedEvents.length ? renderEventsTable(sortedEvents, "events") : null,
      renderSearchEmpty("events", sortedEvents.length ? t("noSearchResults") : t("noEvents"), visibleCount === 0)
    ])
  ]));
}

/** Creates the sort selector shared by compact and modal event lists. */
function renderEventSortControl(context) {
  const node = el("label", { className: "event-sort" }, [
    el("span", {}, t("sortEvents")),
    el("select", {
      className: "select event-sort-select",
      "data-event-sort": context
    }, [
      el("option", { value: "dateDesc" }, t("sortDateDesc")),
      el("option", { value: "dateDescUnconfirmed" }, t("sortDateDescUnconfirmed"))
    ])
  ]);

  node.querySelector("select").value = getEventSortMode();
  return node;
}

/** Creates the button that confirms every unconfirmed event. */
function confirmAllEventsButton() {
  return el("button", {
    className: "button ghost event-confirm-all",
    type: "button",
    "data-confirm-all-events": "true"
  }, t("confirmAll"));
}

/** Renders event rows. */
function renderEventsTable(events, searchScope = "") {
  const headings = [t("date"), t("message")];
  if (state.showEventTraceButtons) headings.push(t("trace"));
  headings.push(t("cost"), t("adminId"), t("confirmation"));

  return el("div", { className: "table-wrap" }, el("table", {}, [
    el("thead", {}, el("tr", {}, headings.map((text) => el("th", {}, text)))),
    el("tbody", {}, events.map(({ event, index }) => el("tr", searchRowAttributes(searchScope, getEventEntrySearchText({ event, index })), [
      el("td", { "data-cell-label": t("date") }, formatDate(event.date)),
      el("td", { "data-cell-label": t("message") }, event.message),
      state.showEventTraceButtons ? el("td", {
        className: "event-trace-cell",
        "data-cell-label": t("trace")
      }, renderTraceLink(event.traceId)) : null,
      el("td", {
        className: "event-cost-cell",
        "data-cell-label": t("cost"),
        "data-empty-cost": hasEventCost(event) ? null : "true"
      }, formatEventCost(event.cost)),
      el("td", {
        className: "event-admin-id-cell",
        "data-cell-label": t("adminId"),
        "data-empty-admin-id": event.adminId ? null : "true"
      }, event.adminId || ""),
      el("td", {
        className: "table-action-cell",
        "data-cell-label": t("confirmation")
      }, renderEventConfirmation(event, index))
    ])))
  ]));
}

/** Checks whether an event has an explicit cost value. */
function hasEventCost(event) {
  return event?.cost !== null && event?.cost !== undefined && event.cost !== "";
}

/** Formats one event cost for display. */
function formatEventCost(cost) {
  return cost === null || cost === undefined || cost === "" ? "" : formatNumber(cost);
}

/** Renders a trace JSON link when an event points to one. */
function renderTraceLink(traceId) {
  if (!traceId) return "";

  return el("a", {
    className: "content-json-link",
    href: apiRoutes.traceJson(traceId),
    target: "_blank",
    rel: "noopener"
  }, t("trace"));
}

/** Renders either the confirmation date or confirm button for an event. */
function renderEventConfirmation(event, index) {
  if (event.confirmedDate) {
    return el("span", { className: "event-confirmed-date" }, formatDate(event.confirmedDate));
  }

  return el("button", {
    className: "button ghost event-confirm",
    type: "button",
    "data-confirm-event": String(index)
  }, t("confirm"));
}

/** Sets the confirmation date on one event. */
function confirmEvent(index) {
  if (!state.profile?.events?.[index] || state.profile.events[index].confirmedDate) return;
  state.profile.events[index].confirmedDate = new Date().toISOString();
}

/** Sets the same confirmation date on every unconfirmed event. */
function confirmAllEvents() {
  if (!state.profile?.events?.length) return;

  const confirmedDate = new Date().toISOString();
  state.profile.events.forEach((event) => {
    if (!event.confirmedDate) event.confirmedDate = confirmedDate;
  });
}

/** Checks whether a profile has unconfirmed events. */
function hasUnconfirmedEvents(events) {
  return events.some((event) => !event.confirmedDate);
}

/** Builds searchable text for one collection item. */
function getCollectionSearchText(content) {
  return [
    content?.title || "",
    content?.bid || "",
    getContentIdentifierLabel(content),
    formatDate(content?.created)
  ].join(" ");
}

/** Builds searchable text for one event entry. */
function getEventEntrySearchText(entry) {
  const event = entry?.event || {};

  return [
    formatDate(event.date),
    event.message || "",
    event.traceId || "",
    formatEventCost(event.cost),
    event.adminId || "",
    formatDate(event.confirmedDate)
  ].join(" ");
}

/** Converts the book kind enum into display text. */
function getBookKind(kind) {
  return Number(kind) === 1 ? t("exams") : t("books");
}

/** Returns the displayed identifier label for one collection item. */
function getContentIdentifierLabel(content) {
  return Number(content?.kind) === 1 ? "EID" : "BID";
}

/** Returns the GUID used for a collection item identifier. */
function getContentIdentifierValue(content) {
  return content?.eid || content?.bid || "";
}

/** Returns the trace id associated with one collection item. */
function getContentTraceId(content) {
  return getContentIdentifierValue(content);
}

/** Returns the active event sort mode. */
function getEventSortMode() {
  return state.eventSortMode === "dateDescUnconfirmed" ? state.eventSortMode : "dateDesc";
}

/** Returns events with their original index sorted by the active event mode. */
function getSortedEventEntries(events) {
  return events
    .map((event, index) => ({ event, index }))
    .sort((left, right) => {
      if (getEventSortMode() === "dateDescUnconfirmed") {
        const leftConfirmed = Boolean(left.event.confirmedDate);
        const rightConfirmed = Boolean(right.event.confirmedDate);
        if (leftConfirmed !== rightConfirmed) return leftConfirmed ? 1 : -1;
      }

      return getDateTime(right.event.date) - getDateTime(left.event.date);
    });
}
