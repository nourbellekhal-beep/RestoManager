(function () {
    function format(total) {
        const minutes = Math.floor(total / 60);
        const seconds = total % 60;
        return minutes + ":" + String(seconds).padStart(2, "0");
    }

    function tickCountdowns() {
        document.querySelectorAll(".countdown").forEach((element) => {
            if (element.dataset.paused === "true") {
                element.textContent = "En pause · " + format(Number(element.dataset.remaining || "0"));
                return;
            }
            if (!element.dataset.ready) return;
            const diff = Math.max(0, Math.round((new Date(element.dataset.ready) - Date.now()) / 1000));
            element.textContent = diff === 0 ? "Passage à prête…" : "Prête dans " + format(diff);
        });
    }

    tickCountdowns();
    setInterval(tickCountdowns, 1000);

    if (document.body.dataset.live !== "1") return;

    const seconds = Math.max(2, Number(document.body.dataset.liveSeconds || "5"));
    let stamp = "";

    async function poll() {
        const active = document.activeElement;
        if (active && ["INPUT", "TEXTAREA", "SELECT"].includes(active.tagName)) return;
        try {
            const response = await fetch("/Live/Stamp", { headers: { "X-Requested-With": "fetch" } });
            if (!response.ok) return;
            const data = await response.json();
            if (stamp && data.stamp !== stamp) location.reload();
            stamp = data.stamp;
        } catch {
            /* la page reste affichée si le serveur ne répond pas */
        }
    }

    setInterval(poll, seconds * 1000);
})();
