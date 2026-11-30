// ----------------------------------------------------------
// Sanitizes untrusted HTML before inserting it into the DOM.
// This is used for markdown and any persisted content that can
// be influenced by users or generated data.
// ----------------------------------------------------------
function sanitizeHtml(untrustedHtml) {

    if (untrustedHtml == null || untrustedHtml === '')
        return '';

    const parser = new DOMParser();
    const documentHtml = parser.parseFromString(String(untrustedHtml), 'text/html');

    const blockedTags = new Set([
        'script', 'iframe', 'object', 'embed', 'form', 'input', 'button', 'select',
        'textarea', 'link', 'meta', 'base'
    ]);

    const allowedTags = new Set([
        'a', 'abbr', 'b', 'blockquote', 'br', 'code', 'dd', 'del', 'div', 'dl', 'dt',
        'em', 'h1', 'h2', 'h3', 'h4', 'h5', 'h6', 'hr', 'i', 'img', 'li', 'ol', 'p',
        'pre', 's', 'small', 'span', 'strong', 'sub', 'sup', 'table', 'tbody', 'td',
        'th', 'thead', 'tr', 'u', 'ul'
    ]);

    const globalAllowedAttributes = new Set([
        'class', 'title', 'lang', 'dir', 'role'
    ]);

    const tagAllowedAttributes = {
        a: new Set(['href', 'target', 'rel']),
        img: new Set(['src', 'alt', 'width', 'height']),
        span: new Set(['data-definition']),
        td: new Set(['colspan', 'rowspan']),
        th: new Set(['colspan', 'rowspan'])
    };

    function isSafeUrl(value, allowImageDataUrl = false) {

        if (value == null)
            return false;

        const trimmedValue = String(value).trim();

        if (trimmedValue === '')
            return false;

        if (trimmedValue.startsWith('#') || trimmedValue.startsWith('/') || trimmedValue.startsWith('./') || trimmedValue.startsWith('../'))
            return true;

        const lowerValue = trimmedValue.toLowerCase();

        if (lowerValue.startsWith('javascript:') || lowerValue.startsWith('vbscript:') || lowerValue.startsWith('file:'))
            return false;

        if (lowerValue.startsWith('data:'))
            return allowImageDataUrl && /^data:image\/[a-z0-9.+-]+;base64,/i.test(trimmedValue);

        try {
            const parsedUrl = new URL(trimmedValue, window.location.origin);
            return parsedUrl.protocol === 'http:' || parsedUrl.protocol === 'https:';
        } catch {
            return false;
        }
    }

    function sanitizeNode(node) {

        Array.from(node.children).forEach(child => sanitizeNode(child));

        if (!(node instanceof Element))
            return;

        const tagName = node.tagName.toLowerCase();

        if (blockedTags.has(tagName)) {
            node.remove();
            return;
        }

        if (!allowedTags.has(tagName)) {
            node.replaceWith(documentHtml.createTextNode(node.textContent || ''));
            return;
        }

        Array.from(node.attributes).forEach(attribute => {

            const attributeName = attribute.name.toLowerCase();
            const attributeValue = attribute.value;
            const tagAttributes = tagAllowedAttributes[tagName] ?? new Set();
            const isDataAttribute = tagName === 'span' && attributeName === 'data-definition';
            const isAllowedAttribute =
                globalAllowedAttributes.has(attributeName) ||
                tagAttributes.has(attributeName) ||
                isDataAttribute;

            if (attributeName.startsWith('on')) {
                node.removeAttribute(attribute.name);
                return;
            }

            if (!isAllowedAttribute) {
                node.removeAttribute(attribute.name);
                return;
            }

            if ((attributeName === 'href' || attributeName === 'src') &&
                !isSafeUrl(attributeValue, tagName === 'img')) {
                node.removeAttribute(attribute.name);
                return;
            }

            if (tagName === 'a' && attributeName === 'target' && attributeValue === '_blank') {
                node.setAttribute('rel', 'noopener noreferrer');
            }
        });
    }

    const container = documentHtml.body ?? documentHtml.createElement('body');
    Array.from(container.children).forEach(child => sanitizeNode(child));
    return container.innerHTML;
}


// ----------------------------------------------------------
// Replaces the element content with sanitized HTML.
// ----------------------------------------------------------
function setSanitizedHtml(element, untrustedHtml) {

    if (element == null)
        return;

    element.innerHTML = sanitizeHtml(untrustedHtml);
}


// ----------------------------------------------------------
// Appends sanitized HTML to an existing element.
// ----------------------------------------------------------
function appendSanitizedHtml(element, untrustedHtml) {

    if (element == null)
        return;

    const fragment = document.createRange().createContextualFragment(sanitizeHtml(untrustedHtml));
    element.appendChild(fragment);
}


// ----------------------------------------------------------
// Appends a textual notice under a question without using
// innerHTML concatenation.
// ----------------------------------------------------------
function appendQuestionNotice(questionTextElement, noticeText) {

    if (questionTextElement == null || noticeText == null || noticeText === '')
        return;

    questionTextElement.appendChild(document.createElement('br'));

    const notice = document.createElement('span');
    notice.style.fontWeight = 'normal';
    notice.textContent = noticeText;
    questionTextElement.appendChild(notice);
}
