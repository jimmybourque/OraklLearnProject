// ----------------------------------------------------------
// Ensure that the left menu toggles between shown and hidden
// for the user. If the right menu is visible, hide it.
// ----------------------------------------------------------
function toggleLeftMainMenu(e) {

    e.stopPropagation();

    let mainMenu = document.getElementById("left-main-menu");
    let button = document.getElementById("left-main-menu-button");

    mainMenu.classList.toggle("show");

    hideRightMenu(e);
    hideTopMenu(e);

    let newLeft = mainMenu.classList.contains("show") ? `min(calc(90vw - 42px), 582px)` : "-31px";
    button.style.transition = "left 0.3s ease-in-out";
    button.style.left = newLeft;
}


// ----------------------------------------------------------
// Hide the left menu if it is visible to the user.
// ----------------------------------------------------------
function hideLeftMenu(e) {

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

    e.stopPropagation();

    let mainMenu = document.getElementById("right-main-menu");
    let button = document.getElementById("right-main-menu-button");

    mainMenu.classList.toggle("show");

    if (mainMenu.classList.contains("show")) {

        setTimeout(() => {
            document.getElementById('collection-search-right')?.blur();
        }, 500);
    }

    hideLeftMenu(e);
    hideTopMenu(e);

    let newRight = mainMenu.classList.contains("show") ? `min(calc(90vw - 42px), 582px)` : "-31px";
    button.style.transition = "right 0.3s ease-in-out";
    button.style.right = newRight;
}


// ----------------------------------------------------------
// Hide the right menu if it is visible to the user.
// ----------------------------------------------------------
function hideRightMenu(e) {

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
// Triggered by the top menu context
// ----------------------------------------------------------
function hideContextMenus(e) {

    hideRightMenu(e);
    hideLeftMenu(e);
}
