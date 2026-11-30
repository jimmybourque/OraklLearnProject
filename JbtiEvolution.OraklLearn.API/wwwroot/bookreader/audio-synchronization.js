// ---------------------------------------------------------------------
// Loads a chapter audio sidecar and highlights the matching reader word.
// Synchronization is deliberately limited to the per-chapter audio player.
// ---------------------------------------------------------------------
const audioSynchronizationControllers = [];
let audioSynchronizationVisibilityHandlersInitialized = false;
let audioSynchronizationWatchdogInitialized = false;

function initializeAudioSynchronizationVisibilityHandlers() {

    if (audioSynchronizationVisibilityHandlersInitialized)
        return;

    function hideAllSynchronizations() {
        audioSynchronizationControllers.forEach(controller => controller.hide());
    }

    function resumeVisibleSynchronizations() {
        audioSynchronizationControllers.forEach(controller => {
            if (!controller.audio.paused && !controller.audio.ended)
                controller.resume();
            else
                controller.reset();
        });
    }

    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'hidden')
            hideAllSynchronizations();
        else
            resumeVisibleSynchronizations();
    });

    window.addEventListener('focus', resumeVisibleSynchronizations);
    window.addEventListener('pageshow', resumeVisibleSynchronizations);
    audioSynchronizationVisibilityHandlersInitialized = true;
}

function initializeAudioSynchronizationWatchdog() {

    if (audioSynchronizationWatchdogInitialized)
        return;

    function reconcileAudioSynchronizationHighlights() {
        const expectedVisibleElements = new Set();
        const expectedHiddenElements = new Set();

        audioSynchronizationControllers.forEach(controller => {
            controller.getExpectedVisibleElements().forEach(element => expectedVisibleElements.add(element));
            controller.getExpectedHiddenElements().forEach(element => expectedHiddenElements.add(element));
        });

        document.querySelectorAll('.audio-sync-active, .audio-sync-entering, .audio-sync-leaving, .audio-sync-hidden')
            .forEach(element => {
                if (expectedVisibleElements.has(element)) {
                    element.classList.remove('audio-sync-hidden');
                    return;
                }

                if (expectedHiddenElements.has(element)) {
                    element.classList.remove('audio-sync-active', 'audio-sync-entering', 'audio-sync-leaving');
                    element.classList.add('audio-sync-hidden');
                    return;
                }

                element.classList.remove('audio-sync-active', 'audio-sync-entering', 'audio-sync-leaving', 'audio-sync-hidden');
            });
    }

    window.setInterval(reconcileAudioSynchronizationHighlights, 250);
    window.addEventListener('focus', reconcileAudioSynchronizationHighlights);
    window.addEventListener('pageshow', reconcileAudioSynchronizationHighlights);
    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible')
            reconcileAudioSynchronizationHighlights();
    });

    audioSynchronizationWatchdogInitialized = true;
}

async function initializeAudioSynchronization() {

    initializeAudioSynchronizationVisibilityHandlers();
    initializeAudioSynchronizationWatchdog();

    const chapters = book.sections.flatMap((section, sectionIndex) =>
        section.chapters.map(chapter => ({
            ...chapter,
            synchronizationKind: sectionIndex === 0
                ? 'introduction'
                : sectionIndex === book.sections.length - 1
                    ? 'conclusion'
                    : 'chapter'
        })));

    for (const chapter of chapters) {
        if (!chapter.audioSynchronizationUrl)
            continue;

        const audio = document.getElementById(`audioChapter${chapter.index}`);
        const chapterElement = document.getElementById(`chapter${chapter.index}`);

        if (!audio || !chapterElement)
            continue;

        initializeChapterAudioSynchronization(chapter, audio, chapterElement);
    }
}

function initializeChapterAudioSynchronization(chapter, audio, chapterElement) {

    let loading = false;
    let initialized = false;
    let readerTokens = null;

    audio.addEventListener('play', async () => {
        if (loading || initialized)
            return;

        loading = true;

        const synchronization = await loadAudioSynchronization(book.bid, chapter.index,
            chapter.audioSynchronizationUrl);
        const allSynchronizationWords = getSynchronizationWords(synchronization);
        readerTokens ??= createReaderWordTokens(chapterElement);

        const words = findBestSynchronizationMatch(chapter, allSynchronizationWords, readerTokens);

        loading = false;

        if (words.length === 0) {
            console.warn(`No reader words could be synchronized for ${chapter.synchronizationKind} ${chapter.index}.`);
            return;
        }

        initialized = true;
        bindAudioSynchronization(audio, words, readerTokens);
    });
}

function getSynchronizationWords(synchronization) {

    const words = synchronization?.words ?? synchronization?.Words ?? [];

    return mergeFrenchElidedSynchronizationWords((Array.isArray(words) ? words : []).map(word => ({
        text: word.text ?? word.Text ?? '',
        start: Number(word.start ?? word.Start),
        end: Number(word.end ?? word.End)
    })).filter(word => word.text && Number.isFinite(word.start) && Number.isFinite(word.end)));
}

function excludeChapterTitleWords(words, chapterTitle) {

    const titleWords = [...(chapterTitle ?? '').matchAll(/[\p{L}\p{N}]+(?:['\u2019\-][\p{L}\p{N}]+)*/gu)]
        .map(match => normalizeLooseSynchronizationWord(match[0]));

    if (titleWords.length === 0)
        return words;

    const searchLimit = Math.min(16, words.length - titleWords.length);

    for (let start = 0; start <= searchLimit; start++) {
        if (titleWords.every((titleWord, index) =>
            normalizeLooseSynchronizationWord(words[start + index].text) === titleWord))
            return words.slice(start + titleWords.length);
    }

    return words;
}

function mergeFrenchElidedSynchronizationWords(words) {

    const prefixes = new Set(['c', 'd', 'j', 'l', 'm', 'n', 'qu', 's', 't']);
    const mergedWords = [];

    for (let index = 0; index < words.length; index++) {
        const currentWord = words[index];
        const nextWord = words[index + 1];

        if (nextWord && prefixes.has(normalizeSynchronizationWord(currentWord.text))) {
            mergedWords.push({
                text: `${currentWord.text}${nextWord.text}`,
                start: currentWord.start,
                end: nextWord.end
            });
            index++;
            continue;
        }

        mergedWords.push(currentWord);
    }

    return mergedWords;
}

function createReaderWordTokens(chapterElement) {

    const root = chapterElement.querySelector('[data-audio-sync-root="true"]')
        ?? chapterElement.querySelector('.chapter-text .text');
    if (!root)
        return [];

    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT, {
        acceptNode(node) {
            const parent = node.parentElement;
            return parent && !parent.closest('pre, code, .acronymtooltiptext')
                ? NodeFilter.FILTER_ACCEPT
                : NodeFilter.FILTER_REJECT;
        }
    });

    const nodes = [];
    while (walker.nextNode())
        nodes.push(walker.currentNode);

    const tokens = [];
    const wordPattern = /[\p{L}\p{N}]+(?:['\u2019\-][\p{L}\p{N}]+)*/gu;

    for (const node of nodes) {
        const text = node.textContent;
        const fragment = document.createDocumentFragment();
        let cursor = 0;

        for (const match of text.matchAll(wordPattern)) {
            fragment.append(document.createTextNode(text.slice(cursor, match.index)));

            const element = document.createElement('span');
            element.className = 'audio-sync-word';
            element.textContent = match[0];
            fragment.append(element);
            tokens.push({ text: normalizeSynchronizationWord(match[0]), element });
            cursor = match.index + match[0].length;
        }

        fragment.append(document.createTextNode(text.slice(cursor)));
        node.replaceWith(fragment);
    }

    return tokens;
}

function matchSynchronizationWords(words, readerTokens) {

    const matchedWords = [];
    let readerCursor = 0;
    let hasStarted = false;
    let consecutiveMisses = 0;

    for (let wordIndex = 0; wordIndex < words.length; wordIndex++) {
        const matchedToken = findMatchingReaderToken(
            words, wordIndex, readerTokens, readerCursor, hasStarted, consecutiveMisses);

        if (matchedToken) {
            readerCursor = matchedToken.index + 1;
            hasStarted = true;
            consecutiveMisses = 0;
            matchedWords.push({
                ...words[wordIndex],
                element: matchedToken.element,
                readerIndex: matchedToken.index
            });
        } else
            consecutiveMisses++;
        }

    return matchedWords;
}

function findMatchingReaderToken(words, wordIndex, readerTokens, readerCursor, hasStarted, consecutiveMisses) {

    const synchronizedText = normalizeSynchronizationWord(words[wordIndex].text);
    let bestMatch = null;
    const maxLookahead = !hasStarted
        ? 256
        : consecutiveMisses >= 3
            ? 128
            : 48;
    const minimumSequenceLength = !hasStarted
        ? 1
        : consecutiveMisses >= 3
            ? 2
            : 1;
    const maximumSequenceLength = consecutiveMisses >= 3 ? 6 : 4;

    for (let readerIndex = readerCursor;
        readerIndex < Math.min(readerTokens.length, readerCursor + maxLookahead);
        readerIndex++) {

        if (readerTokens[readerIndex].text !== synchronizedText)
            continue;

        let sequenceLength = 1;
        while (sequenceLength < maximumSequenceLength
            && wordIndex + sequenceLength < words.length
            && readerIndex + sequenceLength < readerTokens.length
            && normalizeSynchronizationWord(words[wordIndex + sequenceLength].text)
                === readerTokens[readerIndex + sequenceLength].text) {
            sequenceLength++;
        }

        if (sequenceLength < minimumSequenceLength)
            continue;

        if (!bestMatch || sequenceLength > bestMatch.sequenceLength)
            bestMatch = { index: readerIndex, element: readerTokens[readerIndex].element, sequenceLength };
    }

    // The chapter title may be included in the audio but not in the chapter
    // text. Do not require a multi-word anchor here: a transcription can
    // tokenize apostrophes and punctuation differently from the rendered text.

    // After a mismatch, do not jump to another repeated word without a
    // confirming sequence; this prevents an early drift from cascading.
    if (hasStarted && bestMatch && bestMatch.index !== readerCursor && bestMatch.sequenceLength < 2)
        return null;

    return bestMatch;
}

function findBestSynchronizationMatch(chapter, synchronizationWords, readerTokens) {

    if (synchronizationWords.length === 0 || readerTokens.length === 0)
        return [];

    const titleExcludedWords = excludeChapterTitleWords(synchronizationWords, chapter.title);
    const variants = [
        {
            name: 'title-excluded-reader-aligned',
            words: alignSynchronizationWordsToReaderStart(titleExcludedWords, readerTokens)
        },
        {
            name: 'reader-aligned',
            words: alignSynchronizationWordsToReaderStart(synchronizationWords, readerTokens)
        },
        {
            name: 'title-excluded',
            words: titleExcludedWords
        },
        {
            name: 'full-audio',
            words: synchronizationWords
        }
    ];

    let bestMatch = [];
    let bestVariant = null;

    for (const variant of variants) {
        if (variant.words.length === 0)
            continue;

        const matchedWords = matchSynchronizationWords(variant.words, readerTokens);
        const score = matchedWords.length;

        if (score > bestMatch.length) {
            bestMatch = matchedWords;
            bestVariant = variant.name;
        }
    }

    if (bestMatch.length > 0 && bestVariant !== 'title-excluded')
        console.info(`Audio synchronization fallback used for ${chapter.synchronizationKind} ${chapter.index}: ${bestVariant}.`);

    return bestMatch;
}

function normalizeSynchronizationWord(text) {
    return (text ?? '')
        .normalize('NFD')
        .replace(/[\u0300-\u036f]/g, '')
        .toLocaleLowerCase()
        .replace(/[^\p{L}\p{N}]/gu, '');
}

function normalizeLooseSynchronizationWord(text) {

    const normalizedText = normalizeSynchronizationWord(text);
    return normalizedText.length > 3 && normalizedText.endsWith('s')
        ? normalizedText.slice(0, -1)
        : normalizedText;
}

function alignSynchronizationWordsToReaderStart(words, readerTokens) {

    if (words.length === 0 || readerTokens.length === 0)
        return words;

    const searchLimit = Math.min(32, words.length - 1);
    let bestStart = 0;
    let bestLength = 0;

    for (let start = 0; start <= searchLimit; start++) {
        let length = 0;

        while (start + length < words.length
            && length < readerTokens.length
            && normalizeSynchronizationWord(words[start + length].text) === readerTokens[length].text) {
            length++;
        }

        if (length > bestLength) {
            bestStart = start;
            bestLength = length;
        }
    }

    return bestLength >= 4
        ? words.slice(bestStart)
        : words;
}

function bindAudioSynchronization(audio, words, readerTokens) {

    const groups = createSynchronizationGroups(words, readerTokens);
    const allReaderElements = readerTokens.map(token => token.element);
    let activeGroupIndex = -1;
    let previousGroupIndex = -1;
    let animationFrameId = null;
    let lastRenderedAudioTime = null;
    let renderedActiveElements = new Set();
    let renderedLeavingElements = new Set();
    let transitionStartedAtTime = -1;
    const fadeOutDurationMilliseconds = 1360;
    const fadeWindowSeconds = fadeOutDurationMilliseconds / 1000;

    function clearAllHighlightClasses() {
        allReaderElements.forEach(element => element.classList.remove(
            'audio-sync-active', 'audio-sync-entering', 'audio-sync-leaving', 'audio-sync-hidden'));
    }

    function clearRenderedState() {
        renderedActiveElements = new Set();
        renderedLeavingElements = new Set();
    }

    function clearHighlight() {
        clearAllHighlightClasses();
        clearRenderedState();
        activeGroupIndex = -1;
        previousGroupIndex = -1;
        transitionStartedAtTime = -1;
        lastRenderedAudioTime = null;
    }

    function resetSynchronization() {
        stopTracking();
        clearHighlight();
    }

    function applyRenderedState(nextActiveElements, nextLeavingElements) {

        renderedActiveElements.forEach(element => {
            if (!nextActiveElements.has(element))
                element.classList.remove('audio-sync-active');
        });

        renderedLeavingElements.forEach(element => {
            if (!nextLeavingElements.has(element))
                element.classList.remove('audio-sync-leaving');
        });

        nextLeavingElements.forEach(element => {
            element.classList.remove('audio-sync-hidden');
            element.classList.remove('audio-sync-active');
            element.classList.add('audio-sync-leaving');
        });

        nextActiveElements.forEach(element => {
            element.classList.remove('audio-sync-hidden');
            element.classList.remove('audio-sync-leaving');
            element.classList.add('audio-sync-active');
        });

        renderedActiveElements = nextActiveElements;
        renderedLeavingElements = nextLeavingElements;
    }

    function findActiveGroupIndex(time) {

        if (activeGroupIndex >= 0 && time >= groups[activeGroupIndex].start) {
            while (activeGroupIndex + 1 < groups.length
                && groups[activeGroupIndex + 1].start <= time)
                activeGroupIndex++;

            return activeGroupIndex;
        }

        let low = 0;
        let high = groups.length - 1;
        let result = -1;

        while (low <= high) {
            const middle = Math.floor((low + high) / 2);

            if (groups[middle].start <= time) {
                result = middle;
                low = middle + 1;
            } else
                high = middle - 1;
        }

        activeGroupIndex = result;
        return result;
    }

    function peekActiveGroup(time) {
        const groupIndex = findActiveGroupIndex(time);
        return groupIndex >= 0 ? groups[groupIndex] : null;
    }

    function renderHighlight(forceInstant = false) {
        const currentGroupIndex = findActiveGroupIndex(audio.currentTime);
        const currentGroup = currentGroupIndex >= 0 ? groups[currentGroupIndex] : null;

        if (!currentGroup) {
            clearHighlight();
            return;
        }

        const nextActiveElements = new Set(currentGroup.elements);
        const nextLeavingElements = new Set();
        const largeAudioJump = lastRenderedAudioTime !== null
            && audio.currentTime - lastRenderedAudioTime > fadeWindowSeconds / 2;
        const nonSequentialGroupJump = activeGroupIndex >= 0
            && currentGroupIndex > activeGroupIndex + 1;
        const shouldSkipFade = forceInstant
            || activeGroupIndex === -1
            || currentGroupIndex < activeGroupIndex
            || largeAudioJump
            || nonSequentialGroupJump;

        if (shouldSkipFade) {
            previousGroupIndex = -1;
            transitionStartedAtTime = -1;
        } else if (currentGroupIndex !== activeGroupIndex) {
            previousGroupIndex = activeGroupIndex;
            transitionStartedAtTime = audio.currentTime;
        }

        const isFadeWindowActive = previousGroupIndex >= 0
            && transitionStartedAtTime >= 0
            && audio.currentTime - transitionStartedAtTime < fadeWindowSeconds;

        if (isFadeWindowActive) {
            groups[previousGroupIndex].elements.forEach(element => {
                if (!nextActiveElements.has(element))
                    nextLeavingElements.add(element);
            });
        } else {
            previousGroupIndex = -1;
            transitionStartedAtTime = -1;
        }

        activeGroupIndex = currentGroupIndex;
        lastRenderedAudioTime = audio.currentTime;
        applyRenderedState(nextActiveElements, nextLeavingElements);
    }

    function updateWhilePlaying() {
        renderHighlight();

        if (!audio.paused && !audio.ended)
            animationFrameId = requestAnimationFrame(updateWhilePlaying);
        else
            animationFrameId = null;
    }

    function startTracking() {
        if (animationFrameId === null)
            updateWhilePlaying();
    }

    function stopTracking() {
        if (animationFrameId !== null)
            cancelAnimationFrame(animationFrameId);
        animationFrameId = null;
    }

    function hideSynchronizationForBackgroundState() {
        stopTracking();
        clearHighlight();
    }

    function resynchronizeAfterVisibilityChange() {
        if (!audio.paused && !audio.ended) {
            renderHighlight(true);
            startTracking();
        } else
            clearHighlight();
    }

    audio.addEventListener('timeupdate', () => renderHighlight());
    audio.addEventListener('seeked', () => {
        clearHighlight();
        renderHighlight(true);
    });
    audio.addEventListener('play', () => {
        audioSynchronizationControllers.forEach(controller => {
            if (controller.audio !== audio)
                controller.reset();
        });

        renderHighlight(true);
        startTracking();
    });
    audio.addEventListener('playing', startTracking);
    audio.addEventListener('waiting', stopTracking);
    audio.addEventListener('pause', () => {
        stopTracking();
        clearHighlight();
    });
    audio.addEventListener('ended', () => {
        stopTracking();
        clearHighlight();
    });

    audioSynchronizationControllers.push({
        audio,
        getExpectedHiddenElements: () => [],
        getExpectedVisibleElements: () => [
            ...renderedActiveElements,
            ...renderedLeavingElements
        ],
        hide: hideSynchronizationForBackgroundState,
        reset: resetSynchronization,
        resume: resynchronizeAfterVisibilityChange
    });

    renderHighlight(true);
}

function createSynchronizationGroups(words, readerTokens) {

    const minimumWords = 3;
    const maximumWords = 6;
    const maximumSeconds = 1.6;
    const pauseSeconds = 0.45;
    const previousWordOverlapCount = 0;
    const nextWordOverlapCount = 0;
    const endExtensionSlackCount = 2;
    const groups = [];
    let groupWords = [];

    function addGroup() {
        if (groupWords.length === 0)
            return;

        groups.push({
            start: groupWords[0].start,
            end: groupWords[groupWords.length - 1].end,
            words: groupWords
        });
        groupWords = [];
    }

    for (const word of words) {
        const previousWord = groupWords[groupWords.length - 1];

        if (previousWord && word.start - previousWord.end >= pauseSeconds)
            addGroup();

        groupWords.push(word);

        const duration = word.end - groupWords[0].start;
        const endsPhrase = /[.!?;:…]$/.test(word.text.trim());

        if (groupWords.length >= maximumWords
            || (groupWords.length >= minimumWords && (endsPhrase || duration >= maximumSeconds)))
            addGroup();
    }

    addGroup();

    const descriptors = groups.map((group, groupIndex) => {
        const previousGroup = groups[groupIndex - 1];
        const firstMatchedReaderIndex = group.words[0].readerIndex;
        const firstReaderIndex = groupIndex === 0
            ? 0
            : previousGroup
            ? Math.max(previousGroup.words[previousGroup.words.length - 1].readerIndex + 1,
                firstMatchedReaderIndex - previousWordOverlapCount)
            : Math.max(0, firstMatchedReaderIndex - previousWordOverlapCount);
        const lastMatchedReaderIndex = group.words[group.words.length - 1].readerIndex;
        const isLastGroup = groupIndex === groups.length - 1;
        const canSafelyExtendToEnd = isLastGroup
            && lastMatchedReaderIndex >= readerTokens.length - 1 - (nextWordOverlapCount + endExtensionSlackCount);
        const lastReaderIndex = canSafelyExtendToEnd
            ? readerTokens.length - 1
            : lastMatchedReaderIndex;

        return {
            start: group.start,
            end: group.end,
            firstReaderIndex,
            lastReaderIndex
        };
    });

    return descriptors.map((group, groupIndex) => {
        const nextGroup = descriptors[groupIndex + 1];
        const gapCoverageLastReaderIndex = nextGroup
            ? Math.max(group.lastReaderIndex, nextGroup.firstReaderIndex - 1)
            : group.lastReaderIndex;
        const overlapLastReaderIndex = Math.min(readerTokens.length - 1,
            gapCoverageLastReaderIndex + nextWordOverlapCount);

        return {
            start: group.start,
            end: group.end,
            elements: readerTokens.slice(group.firstReaderIndex, overlapLastReaderIndex + 1)
                .map(token => token.element)
        };
    });
}
