window.addEventListener("load", function () {
    document.querySelectorAll('.tab').forEach(tab => {
        tab.addEventListener('click', () => {
            const target = tab.getAttribute('data-tab');

            // Remove active class from all tabs and content
            document.querySelectorAll('.tab, .tab-content').forEach(el => el.classList.remove('active'));

            // Add active class to the selected tab and corresponding content
            tab.classList.add('active');
            document.getElementById(target).classList.add('active');
        });
    });
});