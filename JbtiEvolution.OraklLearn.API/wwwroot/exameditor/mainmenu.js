// ----------------------------------------------------------
// Ensure that the right menu toggles between shown and hidden
// for the user.
// ----------------------------------------------------------
function toggleRightMainMenu(e) {

    e.stopPropagation();

    let mainMenu = document.getElementById("right-main-menu");
    let button = document.getElementById("right-main-menu-button");

    mainMenu.classList.toggle("show");

    let newRight = mainMenu.classList.contains("show") ? `min(calc(135px - 18px), 135px)` : "-31px";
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
// When the user clicks anywhere on the page, hide the right menu.
// ----------------------------------------------------------
document.addEventListener("click", function (e) {

    e.stopPropagation();

    hideRightMenu(e);
});


// ----------------------------------------------------------
// Hide all side menus
// ----------------------------------------------------------
function hideMenusExam(e) {

    hideRightMenu(e);
}


// ----------------------------------------------------------
// Triggered by the top menu context
// ----------------------------------------------------------
function hideContextMenus(e) {

}