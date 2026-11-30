var structureEditing = false;


// ---------------------------------------------------------------------------------------
// Render the book structure with sections and chapters
// ---------------------------------------------------------------------------------------
function renderBookStructureEditor() {

    // Reset states variables
    structureEditing = false;
    currentContentSection = null;
    currentContentChapter = null;
    isBookEditing = null;
    currentBurgerButton = null;
    currentBurgerMenu = null;


    var container = document.getElementById('renderBookStructure');

    if (!container) {
        container = createUserInputsView('viewBookStructureOptions');
        container.id = 'renderBookStructure';
        container.classList.add('user-input');
    } else {
        container.innerHTML = '';
        setUserInputsView(container, 'viewBookStructureOptions');
    }

    const helper = document.createElement('div');
    helper.classList.add('view-description');
    helper.innerText = translationsbd['structureHelperText'][lang];
    container.appendChild(helper);

    container.appendChild(renderBookStructure(bookStructure, true, null, null, null));

    return container;
}



// ------------------------------------------------------
// Valid if the section and chapter definition complies 
// with the business rules.
// ------------------------------------------------------
function IsValidBookStructure() {

    let badStruc = false;
    let badLen = false;
    let minTextLen = 5;

    if (bookStructure.sections != null && bookStructure.sections.length > 0) {

        // Check if there is only the introduction and the conclusion.
        // At least one content section is required.
        if (bookStructure.sections.length === 2)
            badStruc = true;

        for (let s = 0; s < bookStructure.sections.length; s++) {

            var isFirstSection = s === 0;
            var isLastSection = s === bookStructure.sections.length - 1;

            if (!isFirstSection && !isLastSection) {

                if ((bookStructure.sections[s].chapters == null) ||
                    (bookStructure.sections[s].chapters.length == 0) ||
                    (bookStructure.sections[s].title == null) ||
                    (bookStructure.sections[s].title.trim().length == 0)) {
                    badStruc = true;
                    break;
                }

                if (bookStructure.sections[s].title.length < minTextLen) {
                    badLen = true;
                    break;
                }

                // Calculate the number of valid chapter titles (non-null, with text)
                let exists = !bookStructure.sections[s].chapters.some(c => c.title && c.title.trim().length > 0).length;
                if (!exists) {
                    badStruc = true;
                    break;
                }

                if (bookStructure.sections[s].chapters.some(c => c.title.length < minTextLen).length > 0) {
                    badLen = true;
                    break;
                }
            }
        }

        if (badLen) {
            showModal('Un titre de section ou de chapitre doit avoir au moins 5 caractères', 'X');
        }

        if (badStruc) {
            showModal('La structure du livre doit au minimum contenir 1 section et 1 chapitre', 'X');
        }

        return !badStruc && !badLen;
    }
    else {
        showModal('Si vous laisser la structure vide, le g&eacute;n&eacute;rateur choisira les sections et les chapitres sans possibilit&eacute; ult&eacute;rieure d\'une r&eacute;vision de votre part. Confirmer si vous d&eacute;sirez continuer.', '?', 'structure_continue');
        return false;
    }
}