window.addEventListener("load", function () {

    const observer = new MutationObserver(() => {

        const title = document.querySelector(".main .title");
        if (title) {
            title.childNodes[0].textContent = 'Book Generator by AI';
            observer.disconnect(); // Stop observing once found
        }

        const info = document.querySelector(".swagger-ui .info");

        if (info && title) {
            info.style.marginTop = '20px';
            info.style.marginBottom = '0px';

            observer.disconnect(); // Stop observing once found
        }
    });

    observer.observe(document.body, { childList: true, subtree: true });
});