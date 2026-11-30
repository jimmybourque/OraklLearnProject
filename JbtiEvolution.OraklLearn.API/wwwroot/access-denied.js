(function () {
    const language = getLanguage();
    const text = language === "fr"
        ? {
            title: "Accès refusé",
            message: "Vous n’êtes pas autorisé à accéder à ce site Web. Contactez votre administrateur.",
            prefix: "Vous serez déconnecté dans",
            suffix: "secondes."
        }
        : {
            title: "Access denied",
            message: "You are not authorized to access this website. Contact your administrator.",
            prefix: "You will be signed out in",
            suffix: "seconds."
        };

    document.documentElement.lang = language;

    document.title = language === "fr" ? "Accès refusé | Portail JBTI Evolution" : "Access denied | JBTI Evolution Portal";

    document.getElementById("accessDeniedTitle").textContent = text.title;
    document.getElementById("accessDeniedMessage").textContent = text.message;
    document.getElementById("logoutPrefix").textContent = text.prefix;
    document.getElementById("logoutSuffix").textContent = text.suffix;

    const countdown = document.getElementById("logoutCountdown");
    let secondsRemaining = 5;

    const timer = window.setInterval(() => {
        secondsRemaining -= 1;

        if (countdown) {
            countdown.textContent = String(secondsRemaining);
        }

        if (secondsRemaining <= 0) {
            window.clearInterval(timer);
            window.location.replace("/auth/logout");
        }
    }, 1000);

    function getLanguage() {
        try {
            const configuredLanguage = localStorage.getItem("user-settings-selLanguage");
            if (configuredLanguage === "fr" || configuredLanguage === "en") {
                return configuredLanguage;
            }
        } catch {
            // Fall back to the browser language when local storage is unavailable.
        }

        return (navigator.language || "en").toLowerCase().startsWith("fr") ? "fr" : "en";
    }
})();
