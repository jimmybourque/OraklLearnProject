// ----------------------------------------------------------
// Ensure that the left menu toggles between shown and hidden
// for the user. If the right menu is visible, hide it.
// ----------------------------------------------------------
function toggleLeftMainMenu(e = null) {

    if (noticeUserIfActiveTask())
        return;

    clearMenus();

    if (e != null)
        e.stopPropagation();

    if (book == null)
        return;


    let mainMenu = document.getElementById("left-main-menu");
    let button = document.getElementById("left-main-menu-button");

    // When the editor view is active, left menu hidden, and an invalid value is present.
    // This is intended to prevent navigating away from a view that contains invalid data.
    if (!mainMenu.classList.contains("show") && isCurrentViewValid() == false)
        return;

    mainMenu.innerHTML = '';

    const struct = renderBookStructure(book, false, loadView, true, true);
    struct.style.paddingTop = '10px';
    struct.style.paddingLeft = '10px';
    struct.style.paddingRight = '10px';
    mainMenu.appendChild(struct);

    mainMenu.classList.toggle("show");
    isBookEditing = null;

    if (e != null)
        hideTopMenu(e);

    let newLeft = mainMenu.classList.contains("show") ? `min(calc(90vw - 42px), 445px)` : "-31px";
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
// When the user clicks anywhere on the page, hide the left 
// and right menus.
// ----------------------------------------------------------
document.addEventListener("click", function (e) {

    e.stopPropagation();

    hideLeftMenu(e);
});

document.addEventListener("touchstart", function (e) {

    e.stopPropagation();

    hideLeftMenu(e);
}, { passive: false });


// ----------------------------------------------------------
// Triggered by the top menu context
// ----------------------------------------------------------
function hideContextMenus(e) {

    hideLeftMenu(e);
}