(() => {
    const flow = document.querySelector("[data-adoption-flow]");
    if (!flow) return;

    const game = flow.querySelector("[data-adoption-game]");
    const form = flow.querySelector("[data-adoption-form]");
    const fields = flow.querySelector("[data-adoption-fields]");
    const button = game.querySelector("[data-meet-cat]");
    const video = game.querySelector("[data-playing-cat]");
    const quietVideo = game.querySelector("[data-quiet-cat]");
    const status = game.querySelector("[data-play-status]");
    const listen = form.querySelector("[data-adoption-listen]");
    const oath = form.querySelector("[data-adoption-oath]");
    const signature = form.elements.Oath;
    const submit = form.querySelector("[data-adoption-submit]");
    const purr = new Audio(game.dataset.purr);
    purr.volume = .55;

    if (submit) {
        const syncSubmit = () => {
            submit.disabled = signature.value.trim() !== oath.textContent.trim() ||
                !form.elements.AddressId.value;
        };
        form.addEventListener("input", syncSubmit);
        form.addEventListener("change", syncSubmit);
        window.addEventListener("pageshow", syncSubmit);
        syncSubmit();
    }

    if (listen && "speechSynthesis" in window && "SpeechSynthesisUtterance" in window) {
        listen.hidden = false;
        listen.addEventListener("click", () => {
            const message = new SpeechSynthesisUtterance(oath.textContent.trim());
            message.lang = oath.lang === "ar" ? "ar-JO" : "en-US";
            message.rate = .9;
            window.speechSynthesis.cancel();
            window.speechSynthesis.speak(message);
        });
    }

    let pending = false;

    async function playToCue(clip, start, cue) {
        clip.currentTime = start;
        await clip.play();

        if (clip.currentTime >= cue) return;
        await new Promise((resolve, reject) => {
            const listeners = new AbortController();
            const options = { signal: listeners.signal };
            const timeout = setTimeout(() => finish(new Error("Video cue timed out")), 12000);
            function finish(error) {
                clearTimeout(timeout);
                listeners.abort();
                if (error) reject(error);
                else resolve();
            }
            clip.addEventListener("timeupdate", () => {
                if (clip.currentTime >= cue) finish();
            }, options);
            clip.addEventListener("error", () => finish(new Error("Video unavailable")), options);
            clip.addEventListener("ended", () => finish(new Error("Video ended before the cue")), options);
        });
    }

    button.addEventListener("click", async () => {
        if (pending) return;
        pending = true;
        button.disabled = true;
        game.dataset.result = "waiting";
        status.textContent = game.dataset.busy;
        try {
            const data = new FormData();
            data.set("CatId", form.elements.CatId.value);
            data.set("__RequestVerificationToken", form.elements.__RequestVerificationToken.value);
            const response = await fetch(game.dataset.meetUrl, { method: "POST", body: data });
            if (!response.ok) throw new Error("Introduction unavailable");
            const { purred } = await response.json();

            if (!purred) {
                game.dataset.result = "quiet-playing";
                await playToCue(quietVideo, 0, Number(quietVideo.dataset.quietUntil));
                quietVideo.pause();
                game.dataset.result = "quiet";
                status.textContent = game.dataset.quiet;
                button.textContent = game.dataset.retry;
                return;
            }

            game.dataset.result = "playing";
            await playToCue(video, Number(video.dataset.start), Number(video.dataset.purrAt));
            game.dataset.result = "purr";
            status.textContent = game.dataset.complete;
            button.hidden = true;
            fields.hidden = false;
            purr.play().catch(() => {});
        } catch {
            quietVideo.pause();
            video.pause();
            game.dataset.result = "";
            status.textContent = game.dataset.error;
        } finally {
            button.disabled = false;
            pending = false;
        }
    });
})();
