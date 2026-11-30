function toggleMenuHeaders(e) {

    if (book == null) return;

    e.stopPropagation();

    const menu = document.getElementById('menu-headers');
    let display = menu.style.display;

    menu.style.display = (display === 'none' ? 'block' : 'none');
    menu.style.top = 'calc(100% + 4px)';
}


function togglePreview() {

    g_elements.previewActive = !g_elements.previewActive;

    document.querySelectorAll('.enabled-on-editing').forEach(btn => {

        if (btn.id != 'btn-preview') {
            btn.style.opacity = g_elements.previewActive ? 0.5 : 1;
            btn.disabled = g_elements.previewActive;
        }
    });

    document.getElementById('editorOptions').style.display = g_elements.previewActive ? 'none' : '';
    document.getElementById('externalRefNotRenderable').style.display = g_elements.previewActive ? 'none' : '';

    const chapterImage = document.getElementById('imageViewContainer');
    const imageView = document.getElementById('imageView');

    imageView.style.display = imageView.getAttribute('data-has-image') != 'yes' && g_elements.previewActive ? 'none' : null;
    chapterImage.style.backgroundColor = g_elements.previewActive ? '#eee' : 'white';

    document.getElementById('graphicImageView').style.display = g_elements.previewActive ? 'none' : 'flex';

    const title = document.getElementById('partTitleText');
    title.disabled = g_elements.previewActive ? true : false;
    title.style.backgroundColor = g_elements.previewActive ? '#eee' : 'white';
    title.style.border = g_elements.previewActive ? '0px' : null;

    document.getElementById('tagsNotRenderable').style.display = g_elements.previewActive ? 'none' : null;

    editor.togglePreview();
    setHintPositions();

    document.getElementById('content-container').scrollTop = 0;
}


function restoreEditingView() {

    if (g_elements.previewActive)
        togglePreview();
}


function hideMenusEditor() {

}


// ----------------------------------------------------------
// Display the multimedia generator approval popup.
// ----------------------------------------------------------
function showGenMediaModal() {

    if (isCurrentViewValid(true) == true) {

        document.getElementById('gotoGenMediaModal').style.display = 'block';

        document.getElementById('gotoGenMediaModalTitle').innerText = translationsbe['gotoGenMediaModalTitle'][lang];
        document.getElementById('gotoGenMediaModalLine1').innerText = translationsbe['gotoGenMediaModalLine1'][lang];
        document.getElementById('gotoGenMediaModalLine2').innerText = translationsbe['gotoGenMediaModalLine2'][lang];
    } else
        warnBookIsInvalid();
}


// ----------------------------------------------------------
// The user confirmed to proceed to the multimedia generator.
// ----------------------------------------------------------
async function gotoGenBookModal() {

    document.getElementById('gotoGenMediaModal').style.display = 'none';
    await saveBook();

    // KPI reports are editor-only data and must not be sent to the media
    // generator. Keep them in the editor state, but remove them from the
    // transit copy stored for the generator.
    const bookForGeneration = JSON.parse(JSON.stringify(book));
    delete bookForGeneration.kpiReport;
    bookForGeneration.sections?.forEach(section => {
        section.chapters?.forEach(chapter => delete chapter.kpiReport);
    });

    localStorage.setItem(dataTransitPrefix + 'bookDefinition', JSON.stringify(bookForGeneration));

    window.location = `/generator.html?p=bookmedia&bid=${book.bid}`;
}


// ----------------------------------------------------------
// The user canceled proceeding to the multimedia generator.
// ----------------------------------------------------------
function hideGenMediaModal() {

    document.getElementById('gotoGenMediaModal').style.display = 'none';
}


// ----------------------------------------------------------
// Display the text expansion options popup.
// ----------------------------------------------------------
function showTextExpansionModal() {

    if (book == null || noticeUserIfActiveTask())
        return;

    document.getElementById('textExpansionModalTitle').innerText = translationsbe['textExpansionModalTitle'][lang];
    document.getElementById('textExpansionLine').innerText = translationsbe['textExpansionLine'][lang];


    // Render options
    const dephOption = document.getElementById('textExpansionDeph');
    addOptionSelect(dephOption, 'optionTextExpansionDeph', translationsbe['textExpansionDepthOptions'], 'moderate', 0);

    const layoutOption = document.getElementById('textExpansionLayout');
    addOptionSelect(layoutOption, 'optionTextExpansionLayout', translationsbe['layoutOptions'], 'paragraphs', 0);


    // Popup
    const modal = document.getElementById('textExpansionModal');
    modal.style.display = 'block';
}


// ----------------------------------------------------------
// Hide/Cancel the text expansion popup.
// ----------------------------------------------------------
async function hideTextExpansionModal() {

    document.getElementById('textExpansionModal').style.display = 'none';
}


// ----------------------------------------------------------
// Submits the text expansion request.
// ----------------------------------------------------------
async function confirmTextExpansionModal() {

    document.getElementById('textExpansionModal').style.display = 'none';

    let depth = document.getElementById('optionTextExpansionDeph').value;
    localStorage.setItem(dataBookEditor + 'optionTextExpansionDeph', depth);

    let layout = document.getElementById('optionTextExpansionLayout').value;
    localStorage.setItem(dataBookEditor + 'optionTextExpansionLayout', layout);

    let content = easyMDE.codemirror.getValue();

    let sectionTitle = null;
    let chapterTitle = null;

    if (currentSectionIndex != bookSectionIndex_Cover) {
        sectionTitle = book.sections[currentSectionIndex].title;
        chapterTitle = book.sections[currentSectionIndex].chapters[currentChapterIndex].title;
    }

    submitTextExpansion(content, depth, layout, book.title, sectionTitle, chapterTitle);
}


// ----------------------------------------------------------
// Display the content tuner options popup.
// ----------------------------------------------------------
function showContentTunerModal() {

    if (book == null || noticeUserIfActiveTask())
        return;

    document.getElementById('contentTunerModalTitle').innerText = translationsbe['contentTunerModalTitle'][lang];
    document.getElementById('contentTunerLine1').innerText = translationsbe['contentTunerLine1'][lang];
    document.getElementById('contentTunerLine2').innerText = translationsbe['contentTunerLine2'][lang];

    const audienceOptions = document.getElementById('optionContentTunerAudience');
    addOptionSelect(audienceOptions, 'contentTunerAudience', translationsbe['contentTunerAudienceOptions'], 'none', 0);

    const toneOptions = document.getElementById('optionContentTunerTone');
    addOptionSelect(toneOptions, 'contentTunerTone', translationsbe['contentTunerToneOptions'], 'none', 0);

    const languageOptions = document.getElementById('optionContentTunerLanguage');
    addOptionSelect(languageOptions, 'contentTunerLanguage', translationsbe['contentTunerLanguageOptions'], 'none', 0);

    const writingTypeOptions = document.getElementById('optionContentTunerWritingType');
    addOptionSelect(writingTypeOptions, 'contentTunerWritingType', translationsbe['contentTunerWritingTypeOptions'], 'None', 0);

    const cultureOptions = document.getElementById('optionContentTunerCulture');
    addOptionSelect(cultureOptions, 'contentTunerCulture', translationsbe['contentTunerCultureOptions'], 'None', 0);


    const modal = document.getElementById('contentTunerModal');
    modal.style.display = 'block';
}


// ----------------------------------------------------------
// Reset all selected options.
// ----------------------------------------------------------
async function resetTunerOptions() {

    document.getElementById('contentTunerAudience').value = 'none';
    document.getElementById('contentTunerTone').value = 'none';
    document.getElementById('contentTunerLanguage').value = 'none';
    document.getElementById('contentTunerWritingType').value = 'None';
    document.getElementById('contentTunerCulture').value = 'None';
}


// ----------------------------------------------------------
// Hide/Cancel the content tuner popup.
// ----------------------------------------------------------
async function hideContentTunerModal() {

    document.getElementById('contentTunerModal').style.display = 'none';
}


// ----------------------------------------------------------
// Submits the content tuner request.
// ----------------------------------------------------------
async function confirmContentTunerModal() {

    let audience = document.getElementById('contentTunerAudience').value;
    let tone = document.getElementById('contentTunerTone').value;
    let language = document.getElementById('contentTunerLanguage').value;
    let writingType = document.getElementById('contentTunerWritingType').value;
    let culture = document.getElementById('contentTunerCulture').value;

    if (audience == 'none' && tone == 'none' && language == 'none' && writingType == 'None' && culture == 'None') {

        showGenericModal(translationsbe['contentTunerModalTitle'][lang],
            translationsbe['contentTunerOneAdjustment'][lang]);

        return;
    }

    document.getElementById('contentTunerModal').style.display = 'none';

    localStorage.setItem(dataBookEditor + 'contentTunerAudience', audience);
    localStorage.setItem(dataBookEditor + 'contentTunerTone', tone);
    localStorage.setItem(dataBookEditor + 'contentTunerLanguage', language);
    localStorage.setItem(dataBookEditor + 'contentTunerWritingType', writingType);
    localStorage.setItem(dataBookEditor + 'contentTunerCulture', culture);

    let content = easyMDE.codemirror.getValue();
    submitContentTuner(audience, tone, language, content, writingType, culture);
}


// ----------------------------------------------------------
// Display the ai-writer assistant options popup.
// ----------------------------------------------------------
function showWriterModal() {

    if (book == null || noticeUserIfActiveTask())
        return;

    document.getElementById('writerModalTitle').innerText = translationsbe['writerModalTitle'][lang];
    document.getElementById('writerModalLine').innerText = translationsbe['writerModalLine'][lang];


    let ititle = null;
    let ikeywords = null;
    let icontent = null;
    let ireferences = null;

    // Set the description indexes for the json language
    if (currentSectionIndex === bookSectionIndex_Cover) {
        // Summary
        ititle = 0;
        ikeywords = 0;
        icontent = 0;
    } else if (currentSectionIndex === 0) {
        // Introduction
        icontent = 1;
    } else if (currentSectionIndex === book.sections.length - 1) {
        // Conclusion
        icontent = 2;
    } else {
        // Chapter
        ititle = 1;
        ireferences = 0;
        icontent = 3;
    }


    // Set options
    const titleOptions = document.getElementById('optionWriterTitle');
    if (ititle != null)
        addOptionSelect(titleOptions, 'writerTitle', translationsbe['writerTitleOptions'], 'yes', ititle);
    titleOptions.style.display = ititle != null ? null : 'none';

    const keyWordsOptions = document.getElementById('optionWriterKeyWords');
    if (ikeywords != null)
        addOptionSelect(keyWordsOptions, 'writerKeyWords', translationsbe['writerKeyWordsOptions'], 'yes', ikeywords);
    keyWordsOptions.style.display = ikeywords != null ? null : 'none';

    const contentOptions = document.getElementById('optionWriterContent');
    if (icontent != null)
        addOptionSelect(contentOptions, 'writerContent', translationsbe['writerContentOptions'], 'yes', icontent);
    contentOptions.style.display = icontent != null ? null : 'none';

    const externalReferencesOptions = document.getElementById('optionWriterExternalReferences');
    if (ireferences != null)
        addOptionSelect(externalReferencesOptions, 'writerExternalReferences', translationsbe['writerExternalReferences'], 'yes', ireferences);
    externalReferencesOptions.style.display = ireferences != null ? null : 'none';


    const modal = document.getElementById('writerModal');
    modal.style.display = 'block';
}


// ----------------------------------------------------------
// Hide/Cancel the ai-writer popup.
// ----------------------------------------------------------
async function hideWriterModal() {

    document.getElementById('writerModal').style.display = 'none';
}


// ----------------------------------------------------------
// Reset all selected options.
// ----------------------------------------------------------
async function resetWriterOptions() {

    const title = document.getElementById('writerTitle');
    if (title) title.value = 'no';

    const keywords = document.getElementById('writerKeyWords');
    if (keywords) keywords.value = 'no';

    const content = document.getElementById('writerContent');
    if (content) content.value = 'no';

    const references = document.getElementById('writerExternalReferences');
    if (references) references.value = 'no';
}


// ----------------------------------------------------------
// Submits the ai-writer request.
// ----------------------------------------------------------
async function confirmWriterModal() {

    const title = document.getElementById('writerTitle')?.value == 'yes';
    const keyWords = document.getElementById('writerKeyWords')?.value == 'yes';
    const content = document.getElementById('writerContent')?.value == 'yes';
    const references = document.getElementById('writerExternalReferences')?.value == 'yes';

    var sectionIndex = null;
    var chapterIndex = null;
    var scope = null;

    if (currentSectionIndex === bookSectionIndex_Cover)
        scope = 'summary';
    else if (currentSectionIndex === 0)
        scope = 'introduction';
    else if (currentSectionIndex === book.sections.length - 1)
        scope = 'conclusion';
    else {
        scope = 'chapter';
        sectionIndex = currentSectionIndex;
        chapterIndex = currentChapterIndex;
    }

    syncActiveContent();

    function isValidNonChapterScope() {

        let chapterCount = book.sections
            .slice(1, -1) // Removes first and last section (substracting the Introduction and Conclusion)
            .reduce((total, section) => {

                if (!section.chapters)
                    return total;

                const eligibleChapters = section.chapters.filter(chapter =>
                    profile.modelPolicies.contentWriterRequest.contentLength.minimum <= chapter.content.length &&
                    profile.modelPolicies.contentWriterRequest.contentLength.maximum >= chapter.content.length
                );

                return total + eligibleChapters.length;
            }, 0);


        if (chapterCount < profile.modelPolicies.contentWriterRequest.chapterCount.minimum ||
            chapterCount > profile.modelPolicies.contentWriterRequest.chapterCount.maximum) {

            let message = translationsbe['contentWriterMinMaxNonChapterScope'][lang]
                .replace('%MIN%', profile.modelPolicies.contentWriterRequest.chapterCount.minimum)
                .replace('%MAX%', profile.modelPolicies.contentWriterRequest.chapterCount.maximum)
                .replace('%LEN%', profile.modelPolicies.contentWriterRequest.contentLength.minimum);

            showGenericModal(translationsbe['writerModalTitle'][lang], message);
            return false;
        }

        return true;
    }

    function isValidChapterScope() {

        let chapterCount = book.sections
            .slice(1, -1) // Removes first and last section (subtracting the Introduction and Conclusion)
            .reduce((total, section) => !section.chapters ? total : total + section.chapters.length, 0);

        if (chapterCount < profile.modelPolicies.contentWriterRequest.chapterCount.minimum ||
            chapterCount > profile.modelPolicies.contentWriterRequest.chapterCount.maximum) {

            let message = translationsbe['contentWriterMinMaxChapterScope'][lang]
                .replace('%MIN%', profile.modelPolicies.contentWriterRequest.chapterCount.minimum)
                .replace('%MAX%', profile.modelPolicies.contentWriterRequest.chapterCount.maximum);

            showGenericModal(translationsbe['writerModalTitle'][lang], message);
            return false;
        }

        if (references == true) {

            let chapterContent = book.sections[currentSectionIndex].chapters[currentChapterIndex].content;
            let hasValidContent = chapterContent !== null && chapterContent.trim() !== '' && chapterContent.length > 350;

            if (hasValidContent == false && content == false) {
                let message = translationsbe['writerReferenceRequiresContent'][lang]
                    .replace('%OPTION%', translationsbe['writerContentOptions'].label[lang])
                    .replace('%MIN-LEN%', profile.modelPolicies.contentWriterRequest.extRefsMinContentLength);

                showGenericModal(translationsbe['writerModalTitle'][lang], message);
                return false;
            }
        }

        return true;
    }


    // At least one option must be activated.
    if (title == false && keyWords == false && content == false && references == false) {
        showGenericModal(translationsbe['writerModalTitle'][lang], translationsbe['contentWriterSelectOption'][lang]);
        return;
    }

    if ((scope != 'chapter' && !isValidNonChapterScope()) || (scope == 'chapter' && !isValidChapterScope()))
        return;


    // All's good, go!
    document.getElementById('writerModal').style.display = 'none';
    submitTextWriter(scope, title, keyWords, content, references, sectionIndex, chapterIndex);
}


// ----------------------------------------------------------
// Display the content KPI options popup.
// ----------------------------------------------------------
function showContentKpiModal() {

    if (book == null || noticeUserIfActiveTask())
        return;

    if (getActiveCatalogs().length == 0) {

        showGenericModal(translationsbe['kpiSectionTitle'][lang], translationsbe['noActiveIndicatorCatalog'][lang]);
        return;
    }

    document.getElementById('contentKpiModalTitle').innerText = translationsbe['contentKpiModalTitle'][lang];
    document.getElementById('contentKpiLine1').innerText = translationsbe['contentKpiLine1'][lang];
    document.getElementById('contentKpiLine2').innerText = translationsbe['contentKpiLine2'][lang];

    const audienceOptions = document.getElementById('optionContentKpiAudience');
    addOptionSelect(audienceOptions, 'contentKpiAudience', translationsbe['contentTunerAudienceOptions'], 'none', 1);

    const toneOptions = document.getElementById('optionContentKpiTone');
    addOptionSelect(toneOptions, 'contentKpiTone', translationsbe['contentTunerToneOptions'], 'none', 1);

    const languageOptions = document.getElementById('optionContentKpiLanguage');
    addOptionSelect(languageOptions, 'contentKpiLanguage', translationsbe['contentTunerLanguageOptions'], 'none', 1);

    const writingTypeOptions = document.getElementById('optionContentKpiWritingType');
    addOptionSelect(writingTypeOptions, 'contentKpiWritingType', translationsbe['contentTunerWritingTypeOptions'], 'None', 1);

    const cultureOptions = document.getElementById('optionContentKpiCulture');
    addOptionSelect(cultureOptions, 'contentKpiCulture', translationsbe['contentTunerCultureOptions'], 'None', 1);


    const modal = document.getElementById('contentKpiModal');
    modal.style.display = 'block';
}


// ----------------------------------------------------------
// Reset all selected options.
// ----------------------------------------------------------
async function resetContentKpiOptions() {

    document.getElementById('contentKpiAudience').value = 'none';
    document.getElementById('contentKpiTone').value = 'none';
    document.getElementById('contentKpiLanguage').value = 'none';
    document.getElementById('contentKpiWritingType').value = 'None';
    document.getElementById('contentKpiCulture').value = 'None';
}


// ----------------------------------------------------------
// Hide/Cancel the content KPI popup.
// ----------------------------------------------------------
async function hideContentKpiModal() {

    document.getElementById('contentKpiModal').style.display = 'none';
}


// ----------------------------------------------------------
// Submits the content KPI request.
// ----------------------------------------------------------
async function confirmContentKpiModal() {

    let audience = document.getElementById('contentKpiAudience').value;
    let tone = document.getElementById('contentKpiTone').value;
    let language = document.getElementById('contentKpiLanguage').value;
    let writingType = document.getElementById('contentKpiWritingType').value;
    let culture = document.getElementById('contentKpiCulture').value;

    document.getElementById('contentKpiModal').style.display = 'none';

    localStorage.setItem(dataBookEditor + 'contentKpiAudience', audience);
    localStorage.setItem(dataBookEditor + 'contentKpiTone', tone);
    localStorage.setItem(dataBookEditor + 'contentKpiLanguage', language);
    localStorage.setItem(dataBookEditor + 'contentKpiWritingType', writingType);
    localStorage.setItem(dataBookEditor + 'contentKpiCulture', culture);

    let content = easyMDE.codemirror.getValue();
    submitContentKpi(audience, tone, language, content, writingType, culture);
}


// ----------------------------------------------------------
// Display the text restructuring and formatting options popup.
// ----------------------------------------------------------
function showRefactorTextModal() {

    if (book == null || noticeUserIfActiveTask())
        return;

    document.getElementById('refactorTextModalTitle').innerText = translationsbe['refactorTextModalTitle'][lang];
    document.getElementById('refactorTextLine').innerText = translationsbe['refactorTextLine'][lang];


    // Render options
    const layoutOption = document.getElementById('refactorTextLayout');
    addOptionSelect(layoutOption, 'optionRefactorTextLayout', translationsbe['layoutOptions'], 'paragraphs', 0);


    const modal = document.getElementById('refactorTextModal');
    modal.style.display = 'block';
}


// ----------------------------------------------------------
// Hide/Cancel the format text popup.
// ----------------------------------------------------------
function hideRefactorTextModal() {

    document.getElementById('refactorTextModal').style.display = 'none';
}


// ----------------------------------------------------------
// Submit the text formatting request.
// ----------------------------------------------------------
function confirmRefactorTextModal() {

    document.getElementById('refactorTextModal').style.display = 'none';


    let layout = document.getElementById('optionRefactorTextLayout').value;
    localStorage.setItem(dataBookEditor + 'optionRefactorTextLayout', layout);


    let content = easyMDE.codemirror.getValue();
    submitStructureText(content, layout);
}


// ----------------------------------------------------------
// Displays the spelling check modal.
// ----------------------------------------------------------
async function showSpellingCheckModal() {

    if (book == null || noticeUserIfActiveTask())
        return;

    const modal = document.getElementById('spellingCheckModal');
    modal.style.display = 'block';
}


// ----------------------------------------------------------
// Hide/Cancel the text-spelling-check popup.
// ----------------------------------------------------------
async function hideSpellingCheckModal() {

    document.getElementById('spellingCheckModal').style.display = 'none';
}


// ----------------------------------------------------------
// Submits the text-spelling-check request.
// ----------------------------------------------------------
async function confirmSpellingCheckModal() {

    document.getElementById('spellingCheckModal').style.display = 'none';

    let content = easyMDE.codemirror.getValue();
    await submitSpellingCheck(content);
}



function clearMenus(e = null) {

    if (e?.target?.closest?.('.menu-ext-ref-container, .menu-quiz-question-container, .ext-ref-burger-button, .quiz-question-burger-button'))
        return;

    clearHints();
    document.querySelectorAll('.menu-ext-ref-container').forEach(element => element.style.display = 'none');
    document.querySelectorAll('.menu-quiz-question-container').forEach(element => element.style.display = 'none');
}
