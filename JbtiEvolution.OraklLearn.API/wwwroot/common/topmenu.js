async function buildTopMenu(activeModul) {

    const menuTones = {
        generator: {
            background: '#3f6f68',
            border: '#d6e7e1',
            hover: '#345d57'
        },
        editor: {
            background: '#5b5f7d',
            border: '#dddff0',
            hover: '#4d516d'
        },
        reading: {
            background: '#6f5f3f',
            border: '#ece2cf',
            hover: '#5f5135'
        },
        settings: {
            background: '#5f6b72',
            border: '#dde5e8',
            hover: '#505b61'
        }
    };

    const menuButton = document.createElement('div');
    menuButton.id = 'top-main-menu-button';
    menuButton.classList.add('top-main-menu-button');
    menuButton.addEventListener('click', (e) => toggleTopMainMenu(e));
    menuButton.appendChild(document.createElement('div'));
    document.body.insertBefore(menuButton, document.body.firstChild);

    const optionsContainer = document.createElement('div');
    optionsContainer.id = 'top-main-menu';
    optionsContainer.classList.add('top-main-menu');
    optionsContainer.classList.add('no-select');
    document.body.insertBefore(optionsContainer, menuButton);

    const optionsList = document.createElement('div');
    optionsList.classList.add('top-main-menu-container');
    optionsContainer.appendChild(optionsList);

    function getTwoLineMenuLabel(value) {
        const words = String(value || '').trim().split(/\s+/).filter(Boolean);
        if (words.length <= 1) {
            return [words[0] || '\u00a0', '\u00a0'];
        }

        const firstLineLength = Math.ceil(words.length / 2);
        return [
            words.slice(0, firstLineLength).join(' '),
            words.slice(firstLineLength).join(' ')
        ];
    }

    function appendButton(labelId, iconUrl, actionId, queryString, toneId, onClick) {

        const button = document.createElement('div');
        button.classList.add('top-menu-item');

        const tone = menuTones[toneId] ?? menuTones.generator;
        button.style.backgroundColor = tone.background;
        button.style.borderColor = tone.border;
        button.style.boxShadow = '0 12px 28px rgba(24, 39, 31, 0.24)';
        button.style.color = '#ffffff';
        button.addEventListener('mouseenter', () => {
            button.style.backgroundColor = tone.hover;
        });
        button.addEventListener('mouseleave', () => {
            button.style.backgroundColor = tone.background;
        });

        button.addEventListener('click', (e) => {

            e.preventDefault();
            e.stopPropagation();

            if (typeof onClick === 'function')
                onClick(e);
            else if (queryString)
                window.location = `/${actionId}.html${queryString}`;
            else
                window.location = `/${actionId}.html`;
        })
        optionsList.appendChild(button);

        if (iconUrl) {
            const img = document.createElement('img');
            img.src = iconUrl;
            button.appendChild(img);
        }
        else {
            const glyph = document.createElement('div');
            glyph.classList.add('top-menu-glyph');
            glyph.innerText = '×';
            button.appendChild(glyph);
        }

        const label = document.createElement('span');
        label.classList.add('top-menu-label');
        label.style.color = '#ffffff';
        getTwoLineMenuLabel(translations[labelId][lang]).forEach((lineText) => {
            const line = document.createElement('span');
            line.classList.add('top-menu-label-line');
            line.innerText = lineText;
            label.appendChild(line);
        });
        button.appendChild(label);
    }

    appendButton('goToAbout', 'images/menu/about.png', 'index', null, 'settings');
    appendButton('goToBookGenerator', 'images/menu/book-generator.png', 'generator', '?p=bookgen', 'generator');
    appendButton('goToBookEditor', 'images/menu/book-editor.png', 'bookeditor', null, 'editor');
    appendButton('goToBookReader', 'images/menu/book-reader.png', 'bookreader', null, 'reading');
    appendButton('goToBookDeeper', 'images/menu/book-deeper.png', 'generator', '?p=bookdeep', 'generator');
    appendButton('goToExamGenerator', 'images/menu/exam-generator.png', 'generator', '?p=examgen', 'generator');
    appendButton('goToExamEditor', 'images/menu/exam-editor.png', 'exameditor', null, 'editor');
    appendButton('goToExamRevision', 'images/menu/exam-revision.png', 'examrevision', null, 'reading');
    appendButton('goToSettings', 'images/menu/settings.png', 'settings', null, 'settings');
    appendButton('closeTopMenu', null, null, null, 'settings', () => closeTopMainMenu());
}


document.addEventListener('keydown', function (event) {

    if (event.key === 'Escape') {
        closeTopMainMenu();
    }
});


// ----------------------------------------------------------
// Ensure that the top menu toggles between shown and hidden
// for the user. Other menus are hidden when top is displayed.
// ----------------------------------------------------------
function toggleTopMainMenu(e) {

    e.stopPropagation();

    let mainMenu = document.getElementById("top-main-menu");
    let button = document.getElementById("top-main-menu-button");

    mainMenu.classList.toggle("show");

    if (mainMenu.classList.contains("show"))
        button.style.display = 'none';
    else
        button.style.display = null;

    hideContextMenus(e);
}


function closeTopMainMenu() {

    let mainMenu = document.getElementById("top-main-menu");
    let button = document.getElementById("top-main-menu-button");

    if (!mainMenu || !button)
        return;

    mainMenu.classList.remove("show");
    button.style.display = null;
}


// ----------------------------------------------------------
// Hide the top menu if it is visible to the user.
// ----------------------------------------------------------
function hideTopMenu(e) {

    let mainMenu = document.getElementById("top-main-menu");
    let button = document.getElementById("top-main-menu-button");

    if (!mainMenu || !button || !e || !e.target)
        return;

    if (!mainMenu.contains(e.target) && !button.contains(e.target) && mainMenu.classList.contains("show")) {
        closeTopMainMenu();
    }
}


// ----------------------------------------------------------
// When the user clicks anywhere on the page, hide the left 
// and right menus.
// ----------------------------------------------------------
document.addEventListener("click", function (e) {

    e.stopPropagation();

    hideTopMenu(e);
    hideContextMenus(e);
});
