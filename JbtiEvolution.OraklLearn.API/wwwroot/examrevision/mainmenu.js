// ----------------------------------------------------------
// Ensure that the left menu toggles between shown and hidden
// for the user. If the right menu is visible, hide it.
// ----------------------------------------------------------
function toggleLeftMainMenu(e) {

    if (!touchHalt()) return;

    e.stopPropagation();

    document.getElementById('tooltip').style.display = 'none';

    let mainMenu = document.getElementById("left-main-menu");
    let button = document.getElementById("left-main-menu-button");

    mainMenu.classList.toggle("show");

    if (mainMenu.classList.contains("show")) {

        // Refresh the menu content
        renderProjectsCollection();

        clearCollectionUserInputs(mainMenu);

        setTimeout(() => {
            document.getElementById('collection-search-left').blur();
        }, 1000);
    }

    hideRightMenu(e);
    hideTopMenu(e);

    let newLeft = mainMenu.classList.contains("show") ? `min(calc(90vw - 18px), 582px)` : "-31px";
    button.style.transition = "left 0.3s ease-in-out";
    button.style.left = newLeft;
}


// ----------------------------------------------------------
// Hide the left menu if it is visible to the user.
// ----------------------------------------------------------
function hideLeftMenu(e) {

    if (!touchHalt()) return;

    document.getElementById('tooltip').style.display = 'none';

    let mainMenu = document.getElementById("left-main-menu");
    let button = document.getElementById("left-main-menu-button");

    if (!mainMenu.contains(e.target) && !button.contains(e.target) && mainMenu.classList.contains("show")) {
        mainMenu.classList.remove("show");
        button.style.left = "-31px";
    }
}


// ----------------------------------------------------------
// Ensure that the right menu toggles between shown and hidden
// for the user. If the left menu is visible, hide it.
// ----------------------------------------------------------
function toggleRightMainMenu(e) {

    if (!touchHalt()) return;

    e.stopPropagation();

    document.getElementById('tooltip').style.display = 'none';

    let mainMenu = document.getElementById("right-main-menu");
    let button = document.getElementById("right-main-menu-button");

    mainMenu.classList.toggle("show");

    if (mainMenu.classList.contains("show")) {

        clearCollectionUserInputs(mainMenu);

        setTimeout(() => {
            document.getElementById('collection-search-right').blur();
        }, 1000);
    }

    hideLeftMenu(e);
    hideTopMenu(e);

    let newRight = mainMenu.classList.contains("show") ? `min(calc(90vw - 18px), 582px)` : "-31px";
    button.style.transition = "right 0.3s ease-in-out";
    button.style.right = newRight;
}


// ----------------------------------------------------------
// Hide the right menu if it is visible to the user.
// ----------------------------------------------------------
function hideRightMenu(e) {

    if (!touchHalt()) return;

    document.getElementById('tooltip').style.display = 'none';

    let mainMenu = document.getElementById("right-main-menu");
    let button = document.getElementById("right-main-menu-button");

    if (!mainMenu.contains(e.target) && !button.contains(e.target) && mainMenu.classList.contains("show")) {
        mainMenu.classList.remove("show");
        button.style.right = "-31px";
    }
}


// ----------------------------------------------------------
// When the user clicks anywhere on the page, hide the left 
// and right menus.
// ----------------------------------------------------------
document.addEventListener("click", function (e) {

    e.stopPropagation();

    hideRightMenu(e);
    hideLeftMenu(e);
});


// ----------------------------------------------------------
// Hide all side menus
// ----------------------------------------------------------
function hideMenusExam(e) {

    hideRightMenu(e);
    hideLeftMenu(e);
    hideTopMenu(e);
}


// ----------------------------------------------------------
// Cancel the event if the long touch (device only) is 
// activated by the user.
// ----------------------------------------------------------
function touchHalt(e) {

    if (Date.now() - lastTouchTime < DISABLE_CLICK_THRESHOLD) {

        // Prevent any click logic from happening
        e.preventDefault();
        e.stopImmediatePropagation();

        return false; // For older browsers
    }

    return true;
}


// ----------------------------------------------------------
// Triggered by the top menu context
// ----------------------------------------------------------
function hideContextMenus(e) {

    hideRightMenu(e);
    hideLeftMenu(e);
}