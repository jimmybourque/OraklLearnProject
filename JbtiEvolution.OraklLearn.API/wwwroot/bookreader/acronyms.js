// ----------------------------------------------------------
// Centers tooltips horizontally when hovered. If a tooltip overflows 
// the viewport, aligns it to the nearest edge to keep it visible.
// ----------------------------------------------------------
function setHintPositions() {

    document.querySelectorAll('.acronymtooltip').forEach(function (tooltip) {
        tooltip.addEventListener('mouseenter', function () {
            const tip = tooltip.querySelector('.acronymtooltiptext');
            tip.style.left = '50%';
            tip.style.transform = 'translateX(-50%)';
            tip.style.right = '';
            const rect = tip.getBoundingClientRect();
            if (rect.left < 10) {
                tip.style.left = '0';
                tip.style.transform = 'none';
            } else if (rect.right > window.innerWidth) {
                tip.style.left = 'auto';
                tip.style.right = '0';
                tip.style.transform = 'none';
            }
        });
    });
}