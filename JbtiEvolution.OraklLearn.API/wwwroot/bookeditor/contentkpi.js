// -------------------------------------------------------------
// Hide the list of performance measures.
// -------------------------------------------------------------
async function closeContentKpiToolbox() {

    document.getElementById("contentKpiToolbox").style.display = "none";

    if (currentSectionIndex == bookSectionIndex_Cover)
        book.kpiReport = null;
    else
        book.sections[currentSectionIndex].chapters[currentChapterIndex].kpiReport = null;

    markEditorModified();
}


// -------------------------------------------------------------
// Remove a KPI measure from the list of performance measures.
// -------------------------------------------------------------
async function removeKpiMeasure(categoryId) {

    // Will be save in the cache
    if (currentSectionIndex == bookSectionIndex_Cover) {
        book.kpiReport.kpi.measures = book.kpiReport.kpi.measures.filter(item => item.categoryId !== categoryId);
    } else {
        book.sections[currentSectionIndex].chapters[currentChapterIndex].kpiReport.kpi.measures
            = book.sections[currentSectionIndex].chapters[currentChapterIndex].kpiReport.kpi.measures
                .filter(item => item.categoryId !== categoryId);
    }


    document.getElementById(`kpi-measure-${categoryId}`).remove();

    // If no more measures remain, close the list!
    if (document.getElementById("content-kpi-list").innerText.trim() === '')
        closeContentKpiToolbox();

    setKpiVisibleItems();
    markEditorModified();
}


// -------------------------------------------------------------
// Filter KPIs based on the catalog.
// ------------------------------------------------------------- 
async function filterKpiMeasures() {

    const select = document.getElementById('selectKpiCatalog');
    const good = document.getElementById('kpi-good-check').checked;
    const minor = document.getElementById('kpi-minor-check').checked;
    const moderate = document.getElementById('kpi-moderate-check').checked;
    const major = document.getElementById('kpi-major-check').checked;

    const list = document.getElementById('content-kpi-list');

    Array.from(list.children).forEach(child => {

        if (select.value == 'All' ||
            child.getAttribute('data-catalog') == select.value) {

            let severity = child.getAttribute('data-level');

            if ((good && severity == "Good") ||
                (minor && severity == "Minor") ||
                (moderate && severity == "Moderate") ||
                (major && severity == "Major")) {

                child.style.display = null;

            } else {
                child.style.display = 'none';
            }

        } else {
            child.style.display = 'none';
        }
    });

    setKpiVisibleItems();
}


// -------------------------------------------------------------
// Display the number of visible KPI.
// -------------------------------------------------------------
function setKpiVisibleItems() {

    const list = document.getElementById('content-kpi-list');
    const count = Array.from(list.children).filter(child => child.style.display != 'none').length;

    let singular = translationsbe['itemLabel'][lang];
    let plurial = translationsbe['itemsLabel'][lang];

    document.getElementById('kpi-item-count').innerText = `${count} ${count > 1 ? plurial : singular}`;
}


// -------------------------------------------------------------
// Remove a KPI measure from the list of performance measures.
// -------------------------------------------------------------
async function renderContentKpiMeasures(report) {

    // Will be save in the cache
    if (currentSectionIndex == bookSectionIndex_Cover)
        book.kpiReport = report;
    else
        book.sections[currentSectionIndex].chapters[currentChapterIndex].kpiReport = report;


    var style = document.createElement('style');
    style.innerHTML = `.cm-custom-highlight { background-color: yellow; }`;
    document.head.appendChild(style);

    renderKpiCatalog();

    const list = document.getElementById('content-kpi-list');
    list.innerHTML = null;

    report.kpi.measures.forEach((measure) => {

        const row = document.createElement('div');
        row.id = `kpi-measure-${measure.categoryId}`;
        row.setAttribute('data-catalog', measure.catalog);
        row.classList.add('content-kpi-measure');
        row.setAttribute('data-level', measure.severity);
        list.appendChild(row);


        // Category
        const categContainer = document.createElement('div');
        categContainer.classList.add('name');
        row.appendChild(categContainer);

        const severity = document.createElement('div');
        severity.id = `kpi-dot-examples-${measure.categoryId}`;
        categContainer.appendChild(severity);

        if (measure.severity == 'Minor') {
            row.style.boxShadow = '#94D82D 2px 1px 3px';
            severity.classList.add('kpi-level1-dot');
        } else if (measure.severity == 'Moderate') {
            row.style.boxShadow = '#FCC419 2px 1px 3px';
            severity.classList.add('kpi-level2-dot');
        } else if (measure.severity == 'Major') {
            row.style.boxShadow = '#FA759E 2px 1px 3px';
            severity.classList.add('kpi-level3-dot');
        }

        const name = document.createElement('span');
        name.innerText = getKpiName(measure.categoryId, measure.categoryName);
        categContainer.appendChild(name);

        const remove = document.createElement('button');
        remove.classList.add('close-kpi-row');
        remove.innerText = 'x';
        remove.addEventListener('click', () => removeKpiMeasure(measure.categoryId));
        categContainer.appendChild(remove);


        // Detail
        const description = document.createElement('div');
        description.classList.add('detail');
        description.innerText = measure.description;
        row.appendChild(description);

        const recommendation = document.createElement('div');
        recommendation.classList.add('recommendation');
        recommendation.innerText = measure.recommendation;
        row.appendChild(recommendation);

        const buttonContainer = document.createElement('div');
        buttonContainer.style.display = 'flex';
        buttonContainer.style.flexDirection = 'column';
        row.appendChild(buttonContainer);

        const examplesContainer = document.createElement('div');
        examplesContainer.style.display = 'flex';
        examplesContainer.style.flexDirection = 'column';
        row.appendChild(examplesContainer);

        if (measure.severity != 'Good') {

            const sampling = document.createElement('button');
            sampling.id = `kpi-measure-${measure.categoryId}-sample-button`;
            sampling.innerText = translationsbe['kpiGenerateExamples'][lang];
            sampling.classList.add('kpi-generate-examples');
            sampling.setAttribute('data-color', measure.severity);

            if (measure.examples?.length > 0) {

                sampling.style.display = 'none';
                examplesContainer.innerHTML = '';
                renderContentKpiMeasureExample(measure.examples, examplesContainer, measure, true);

            } else {
                sampling.addEventListener('click', () => {

                    if (noticeUserIfActiveTask())
                        return;

                    sampling.style.display = 'none';
                    severity.style.backgroundColor = '#9e5926';

                    buttonContainer.style.display = 'none';
                    renderKpiExampleProgress(examplesContainer);

                    if (currentSectionIndex == bookSectionIndex_Cover)
                        submitContentKpiExamples(book.summary, measure, severity.id, examplesContainer);
                    else {
                        const content = book.sections[currentSectionIndex].chapters[currentChapterIndex].content;
                        submitContentKpiExamples(content, measure, severity.id, examplesContainer);
                    }
                });
            }

            row.appendChild(sampling);
        }
    });

    document.getElementById("contentKpiToolbox").style.display = 'flex';
    setKpiVisibleItems();
    setCache();
}


// -------------------------------------------------------------
// Displays the animation (running wheel).
// -------------------------------------------------------------
function renderKpiExampleProgress(container) {

    const box = document.createElement('div');
    box.style.width = '100%';
    box.style.backgroundColor = 'white';
    box.style.borderRadius = '5px';
    box.style.display = 'flex';
    box.style.justifyContent = 'center';
    box.style.marginTop = '5px';
    container.appendChild(box);

    const progress = document.createElement('img');
    progress.src = '/images/wheel_progress.gif';
    progress.height = '48';
    progress.width = '48';
    box.appendChild(progress);
}


// -------------------------------------------------------------
// If the request fails, restore the "Generate examples" functionality.
// -------------------------------------------------------------
function stopContentKpiMeasureExample(container, measure) {

    container.innerHTML = '';
    document.getElementById(`kpi-measure-${measure.categoryId}-sample-button`).style.display = 'block';
}


// -------------------------------------------------------------
// Add all examples related to the KPI measure.
// -------------------------------------------------------------
function renderContentKpiMeasureExample(examples, container, measure, defaultCollapsed) {

    container.innerHTML = '';

    measure.examples = examples;
    examples.forEach((example, index) => example.index = index);

    const collapseContainer = document.createElement('div');
    collapseContainer.style.display = 'flex';
    collapseContainer.style.justifyContent = 'center';
    container.appendChild(collapseContainer);

    const collapse = document.createElement('img');
    collapseContainer.appendChild(collapse);

    const dataContainer = document.createElement('div');
    container.appendChild(dataContainer);

    // Collapse/Expand examples
    const downIcon = '../images/icons8/id-37352-size-16-color-000000-2d5a82f3.png';
    const upIcon = '../images/icons8/id-37351-size-16-color-000000-63f6be2a.png';

    collapse.src = downIcon;
    collapse.height = 16;
    collapse.width = 16;
    collapse.style.cursor = 'pointer';
    collapse.addEventListener('click', () => {

        if (dataContainer.style.display == 'none') {
            collapse.src = downIcon;
            dataContainer.style.display = null;
        } else {
            collapse.src = upIcon;
            dataContainer.style.display = 'none';
        }
    });


    // Render example cards
    examples.forEach(example => {

        const row = document.createElement('div');
        row.classList.add('example-kpi-row')
        dataContainer.appendChild(row);

        const exampleContainer = document.createElement('div');
        exampleContainer.classList.add('example-kpi-row-header');
        row.appendChild(exampleContainer);

        const ex = document.createElement('div');
        ex.classList.add('example');
        ex.innerText = example.example.length > 75
            ? example.example.substring(0, 70) + '...'
            : example.example;
        exampleContainer.appendChild(ex);

        const remove = document.createElement('button');
        remove.classList.add('close-kpi-row');
        remove.innerText = 'x';
        remove.addEventListener('click', () => {

            row.remove();

            measure.examples = measure.examples.filter(ex => ex.index != example.index);

            if (dataContainer.querySelectorAll('.example-kpi-row').length == 0)
                container.remove(); // No more left

            markEditorModified();
        });

        exampleContainer.appendChild(remove);

        row.addEventListener('mouseenter', () => {

            // Highlight the text
            highlightText(example.example);
        });

        const re = document.createElement('div');
        re.classList.add('recommendation');
        re.innerText = example.recommendation;
        row.appendChild(re);
    });

    if (defaultCollapsed) {
        collapse.src = upIcon;
        dataContainer.style.display = 'none';
    }
}


// -------------------------------------------------------------
// Identify the KPI measure name corresponding to the current UI language.
// -------------------------------------------------------------
function getKpiName(id, name) {

    let measure = translationsbe['kpiMeasureNames'].find(m => m.id == id);

    if (measure)
        return measure[lang];

    return name;
}


// -------------------------------------------------------------
// Render the KPI catalog in the selection box.
// -------------------------------------------------------------
function renderKpiCatalog() {

    document.getElementById('kpiSectionTitle').innerText = translationsbe['kpiSectionTitle'][lang];

    const select = document.getElementById('selectKpiCatalog');
    select.innerHTML = null;

    translationsbe['kpiCatalogs'].forEach(catalog => {

        const readability = document.createElement('option');
        readability.value = catalog.value;
        readability.innerText = catalog[lang];
        select.appendChild(readability);
    });

    // Defaults catalog and filters
    document.getElementById('selectKpiCatalog').value = 'All';

    document.getElementById('kpi-good-check').checked = true;
    document.getElementById('kpi-minor-check').checked = true;
    document.getElementById('kpi-moderate-check').checked = true;
    document.getElementById('kpi-major-check').checked = true;
}