window.addEventListener("load", function () {
    const observer = new MutationObserver(() => {
        const title = document.querySelector(".main .title");
        const info = document.querySelector(".swagger-ui .info");

        if (title) {
            title.childNodes[0].textContent = "Book Generator Admin API";
        }

        if (info && title) {
            info.style.marginTop = "20px";
            info.style.marginBottom = "0px";
            observer.disconnect();
        }
    });

    observer.observe(document.body, { childList: true, subtree: true });
});
