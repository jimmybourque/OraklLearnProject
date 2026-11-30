var markers = [];
var easyMdeHints = [];
var setTimeoutClearHintsId = null;
var easyMdeMaxLength = 1;


// -------------------------------------------------------------
// Render the MD code to HTML.
// -------------------------------------------------------------
function previewEasyMdeRender(plainText) {

    try {

        const md = window.markdownit();
        md.use(htmlRender_AcrTag);
        return md.render(plainText);

    } catch (e) {

        console.error("Rendering markdown failed :", e);
        return `<p><em>${JSON.stringify(e)}</em></p>`;
    }
}


// -------------------------------------------------------------
// Initialize the Markdown editor.
// -------------------------------------------------------------
function initializeEditor() {

    easyMDE = new EasyMDE({
        element: document.getElementById("markdown-editor"),
        spellChecker: false,
        autosave: {
            enabled: true,
            uniqueId: "content-editor",
            delay: 10000,
        },
        autosave: { enabled: false },
        toolbar: false,
        status: false,
        previewRender: previewEasyMdeRender
    });

    easyMDE.codemirror.on("beforeChange", function (instance, change) {
        const maxLen = easyMdeMaxLength;

        // The current text in the editor
        const currentText = instance.getValue();

        // The text that's going to be replaced
        const start = instance.indexFromPos(change.from);
        const end = instance.indexFromPos(change.to);
        const removedLength = end - start;

        // The new text to be inserted (could be multiline)
        const incomingText = change.text.join("\n");
        const incomingLength = incomingText.length;

        // The new total length if this change is allowed
        const newLength = currentText.length - removedLength + incomingLength;

        // If new total length exceeds max, trim the incoming text
        if (newLength > maxLen) {
            // Allowed number of characters to insert
            const allowedLength = maxLen - (currentText.length - removedLength);

            // Truncate only if there's at least some allowedLength
            if (allowedLength > 0) {
                const allowedText = incomingText.slice(0, allowedLength);
                change.update(change.from, change.to, [allowedText]);
            } else {
                change.cancel();
            }
        }
    });


    // > Cursor position
    function updatePosition() {

        const cursor = easyMDE.codemirror.getCursor(); // {line, ch}
        const line = cursor.line + 1; // Line is 0-indexed
        const column = cursor.ch + 1; // Column is 0-indexed

        g_elements.positionAlert.textContent = `pos=${line}:${column}`;
    }

    // > Word count
    function updateWordCount() {

        const text = easyMDE.codemirror.getValue();
        const words = text.trim().split(/\s+/).filter(Boolean).length;

        // Get word count
        let label = translationsbe['stateWords'][lang];
        g_elements.wordCountAlert.textContent = `${words} ${label}`;

        let maxLen;
        if (currentSectionIndex == bookSectionIndex_Cover)
            maxLen = profile.modelPolicies.book.summaryLength.maximum;
        else
            maxLen = profile.modelPolicies.book.chapters.contentLength.maximum;

        g_elements.textLengthAlert.textContent = `${text.length}/${maxLen}`;
        g_elements.textLengthAlert.style.backgroundColor = (text.length > maxLen - 250) ? '#9E5F26' : '#777';
    }

    function updateStatus() {
        updatePosition();
        updateWordCount();
    }

    easyMDE.codemirror.on("cursorActivity", updateStatus);
    updateStatus();

    easyMDE.codemirror.on("change", () => {

        if (g_elements.modificationStateLocked == false) {
            markEditorModified();
            easyMDEModified = true;
        }
    });

    easyMDE.codemirror.getWrapperElement().addEventListener('click', () => clearMenus());

    return easyMDE;
}


// -------------------------------------------------------------
// Return the EasyMDE definition for a button with the action:
// extract the Markdown code to another browser tab
// -------------------------------------------------------------
function getBtnDef_MarkdownCode() {

    return {
        name: "Extract",
        action: function customOpenText(editor) {

            const markdown = editor.value();
            const win = window.open();
            win.document.write('<pre>' + markdown.replace(/</g, '&lt;').replace(/>/g, '&gt;') + '</pre>');
        },
        title: "Extract Markdown Code",
        className: "fa fa-star"
    };
}


// -------------------------------------------------------------
// Transform the ACR tag (term and its definition) into an HTML
// element.Display a tooltip element similar to a popup.
// -------------------------------------------------------------
function htmlRender_AcrTag(md) {

    md.inline.ruler.before('emphasis', 'acr_custom_tag',

        function (state, silent) {

            const start = state.pos;
            const src = state.src.slice(start);

            const match = src.match(/^\[\[acr\s+def=(.*?)\]\]([\s\S]*?)\[\[\/acr\]\]/);

            if (!match)
                return false;

            const term = match[2].trim();
            const content = match[1].trim();

            if (!silent) {
                const token = state.push('html_inline', '', 0);
                token.content = `<span class="acronymtooltip">${term}<span class="acronymtooltiptext">${content}</span></span>`;
            }

            state.pos += match[0].length;
            return true;
        });
}


// -------------------------------------------------------------
// Gradually reduce the header size from the largest to the smallest.
// In step 7, after the sequence from 1 to 6, the header is removed.
// -------------------------------------------------------------
function incrementHeading() {

    const cm = editor.codemirror;
    const cursor = cm.getCursor();
    const lineContent = cm.getLine(cursor.line);

    let newContent;
    if (/^###### /.test(lineContent)) {
        // Reset to plain text
        newContent = lineContent.replace(/^###### /, '');
    } else if (/^# /.test(lineContent)) {
        newContent = lineContent.replace(/^# /, '## ');
    } else if (/^## /.test(lineContent)) {
        newContent = lineContent.replace(/^## /, '### ');
    } else if (/^### /.test(lineContent)) {
        newContent = lineContent.replace(/^### /, '#### ');
    } else if (/^#### /.test(lineContent)) {
        newContent = lineContent.replace(/^#### /, '##### ');
    } else if (/^##### /.test(lineContent)) {
        newContent = lineContent.replace(/^##### /, '###### ');
    } else {
        newContent = '# ' + lineContent;
    }

    cm.replaceRange(newContent, { line: cursor.line, ch: 0 }, { line: cursor.line, ch: lineContent.length });
}


// -------------------------------------------------------------
// Insert a markdown table
// -------------------------------------------------------------
function insertMarkdownTable() {

    const cm = editor.codemirror;
    const cursor = cm.getCursor(); // get current cursor position
    const line = cursor.line;

    let column = translationsbe['columnTableTitle'][lang];
    let cell = translationsbe['textTableCell'][lang];

    const table =
        `| ${column} A | ${column} B | ${column} C |
|---------------|---------------|---------------|
| ${cell} A1 | ${cell} B1 | ${cell} C1 |
| ${cell} A2 | ${cell} B2 | ${cell} C2 |

`;

    // Insert table at the beginning of the next line
    cm.replaceRange(
        "\n" + table,
        { line: line + 1, ch: 0 }
    );
}


// -------------------------------------------------------------
// Insert the custom tag for an acronym definition.
// -------------------------------------------------------------
function insertAcronym() {

    const cm = editor.codemirror;
    const selectedText = cm.getSelection();

    if (selectedText) {

        const prefix = '[[acr def=';
        const defText = 'DEFINITION';
        const middle = `]]${selectedText}[[/acr]]`;
        const embedCode = `${prefix}${defText}${middle}`;

        const from = cm.getCursor("from"); // Start of selection
        const to = cm.getCursor("to");     // End of selection

        // Replace selection with the embed code
        cm.replaceSelection(embedCode);

        // Recalculate position of "DEFINITION" after insertion
        const defStart = {
            line: from.line,
            ch: from.ch + prefix.length
        };
        const defEnd = {
            line: from.line,
            ch: from.ch + prefix.length + defText.length
        };

        // Set selection on "DEFINITION"
        cm.setSelection(defStart, defEnd);

        editor.codemirror.focus();
    }
}


// ---------------------------------------------------------------------
// Retrieves the start and end positions of a text segment in the editor.
// ---------------------------------------------------------------------
function getTextOffset(cm, match, originalText) {

    const entirePhrase = match.entire_phrase;
    const original = match.original;

    // For increased accuracy, perform an initial search using the full phrase.
    const phraseIndex = originalText.indexOf(entirePhrase);
    if (phraseIndex === -1) return;

    // Then, search using the text contained within the phrase.
    const innerIndex = entirePhrase.indexOf(original);
    if (innerIndex === -1) return;

    const startIndex = phraseIndex + innerIndex;
    const endIndex = startIndex + original.length;

    return { from: cm.posFromIndex(startIndex), to: cm.posFromIndex(endIndex) };
}


// ---------------------------------------------------------------------
// Highlights all text identified as spelling errors by the AI.
// ---------------------------------------------------------------------
function highlightErrors(cm, originalText, matches) {

    clearMarkers();

    matches.forEach((match, matchIndex) => {

        const replacement = match.replacements?.[0];
        if (!replacement) return;

        var position = getTextOffset(cm, match, originalText);
        if (position == null) return;

        const marker = cm.markText(position.from, position.to, {
            className: "cm-error-highlight",
            title: `${matchIndex}`,
            clearOnEnter: false
        });

        markers.push({ index: matchIndex, marker: marker, match: match });
    });

    cm.getWrapperElement().addEventListener("mouseover", (e) => displaySpellingOptions(e, cm));

    listenOnTouchStart(cm);
}

function displaySpellingOptions(e, cm) {

    // Triggers actions exclusively for text marked as a spelling error.
    if (e.target.classList.contains("cm-error-highlight")) {

        // Applies a workaround for EasyMDE's limitation by utilizing the supported 'title' 
        // attribute in cm.markText() to store and transfer the correction index, as custom 
        // attributes are not supported.
        if (e.target.title) {
            e.target.setAttribute('match-index', e.target.title);
            e.target.removeAttribute('title');
        }

        // Ensures all previous hints are removed before applying a new one
        clearMenus();

        let index = e.target.getAttribute('match-index');
        const marker = markers.find(item => item.index == index);

        const refreshedText = easyMDE.codemirror.getValue();

        const container = document.createElement("div");
        container.classList.add('cm-hover-tooltip');
        container.classList.add('cm-hint-hover');

        let x = (e.pageX - 60);
        if (x < 0)
            x = 0;

        container.style.left = x + "px";
        container.style.top = (e.pageY + 20) + "px";

        const appendLine = (textLabelId, textValue, backgroundColor, color, delegate) => {

            const line = document.createElement('div');
            line.classList.add('line');
            line.style.backgroundColor = backgroundColor;
            line.style.color = color;
            line.addEventListener('click', () => delegate());
            line.addEventListener('pointerdown', () => delegate());

            //const label = document.createElement('span');
            //label.classList.add('label');
            //label.innerText = textLabelId;
            //line.appendChild(label);

            const value = document.createElement('div');
            value.classList.add('value');
            value.innerText = textValue;
            value.style.alignItems = 'center';
            value.style.padding = '5px';
            line.appendChild(value);

            container.appendChild(line);
        };

        const message = document.createElement('div');
        message.classList.add('message');
        message.innerText = marker.match.message;
        container.appendChild(message);


        // Replace the text
        appendLine(translationsbe['spellingKeep'][lang],
            marker.match.original,
            '#FFE6E6', '#922',
            () => {
                marker.marker.clear();
                clearMenus();
            });


        // Keep the original text
        marker.match.replacements?.forEach(replacement => {

            appendLine(translationsbe['spellingReplace'][lang],
                replacement, '#E6FFE6', '#272',
                () => {

                    // Refresh the entire_phrase
                    // > This is needed when another correction has been applied within the same
                    //   sentence.
                    // > That ensures the entire phrase is updated to the match object.
                    console.log(marker);
                    marker.match.entire_phrase = marker.marker.lines[0].text;

                    var _position = getTextOffset(cm, marker.match, refreshedText);
                    cm.replaceRange(replacement, _position.from, _position.to);

                    marker.marker.clear();
                    clearMenus();
                });
        });


        document.body.appendChild(container);
        easyMdeHints.push(container);
        setTimeoutClearHints();
    }
}


// ---------------------------------------------------------------------
// Removes highlighting from all text marked as spelling errors.
// ---------------------------------------------------------------------
function clearMarkers() {

    markers.forEach(marker => {
        if (marker != null)
            marker.marker.clear();
    });

    markers = [];
}


// ---------------------------------------------------------------------
// Schedules a timeout to hide the currently visible spelling hint.
// ---------------------------------------------------------------------
function setTimeoutClearHints() {

    if (setTimeoutClearHintsId != null)
        clearTimeout(setTimeoutClearHintsId);

    setTimeoutClearHintsId = setTimeout(function () {
        clearMenus();
    }, 10000);
}


// ---------------------------------------------------------------------
// Clears all currently displayed spelling hints.
// Cancels any scheduled timeout actions.
// ---------------------------------------------------------------------
function clearHints() {

    clearTimeoutClearHints();

    easyMdeHints.forEach(hint => hint.remove());
    easyMdeHints = [];
}


// ---------------------------------------------------------------------
// Cancels any scheduled timeout actions to hide hints
// ---------------------------------------------------------------------
function clearTimeoutClearHints() {

    if (setTimeoutClearHintsId != null)
        clearTimeout(setTimeoutClearHintsId);

    setTimeoutClearHintsId = null;
}


// ---------------------------------------------------------------------
// To display spelling options on Android
// ---------------------------------------------------------------------
function listenOnTouchStart(cm) {

    document.addEventListener("touchstart", (e) => {

        const touch = e.touches[0];
        const target = document.elementFromPoint(touch.clientX, touch.clientY);

        if (target instanceof HTMLSpanElement) {

            displaySpellingOptions({
                pageX: touch.pageX,
                pageY: touch.pageY,
                target: target
            }, cm);
        }
    });
}


// ---------------------------------------------------------------------
// Highlight the text within the editor.
// ---------------------------------------------------------------------
let currentHighlightMark = null;
function highlightText(textToFind) {

    const cm = easyMDE.codemirror;

    // Remove previous highlight
    if (currentHighlightMark) {
        currentHighlightMark.clear();
        currentHighlightMark = null;

        var cursor = cm.getCursor();
        cm.setSelection(cursor, cursor);
    }

    const fullText = cm.getValue();
    const index = fullText.indexOf(textToFind);

    if (index === -1) {
        return;
    }

    // Find position as {line, ch}
    const startPos = cm.posFromIndex(index);
    const endPos = cm.posFromIndex(index + textToFind.length);

    cm.focus();
    cm.setSelection(startPos, endPos);

    // Save the mark so we can clear it later
    currentHighlightMark = cm.markText(startPos, endPos, { className: "cm-custom-highlight" });
}