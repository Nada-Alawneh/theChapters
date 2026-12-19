(() => {
    const widget = document.querySelector("[data-chapter-assistant]");
    if (!widget) return;

    const panel = widget.querySelector(".chapters-chat-panel");
    const toggle = widget.querySelector(".chapters-assistant-toggle");
    const close = widget.querySelector(".chapters-chat-close");
    const log = widget.querySelector(".chapters-chat-log");
    const form = widget.querySelector(".chapters-chat-form");
    const input = form.querySelector('input[type="text"]');
    const submit = form.querySelector('button[type="submit"]');
    const token = form.querySelector('input[name="__RequestVerificationToken"]').value;
    const clear = widget.querySelector(".chapters-chat-clear");
    const suggestions = widget.querySelector(".chapters-chat-suggestions");
    const greeting = log.querySelector(".chapters-chat-bubble").cloneNode(true);
    const legacyKey = "the-chapters.chat.v1";
    const scope = widget.dataset.scope;
    const storageKey = "the-chapters.chat.v2." + scope;
    const openKey = storageKey + ".open";
    const persistent = scope.startsWith("customer-");
    const history = [];
    let pendingRequest;
    let restoreOpen = false;
    let needsHistoryRender = false;

    function decodeHistory(value) {
        const turns = JSON.parse(value || "null");
        return Array.isArray(turns) ? turns.filter(turn => turn &&
            (turn.role === "user" || turn.role === "assistant") && typeof turn.text === "string") : [];
    }

    function transcriptStorage() {
        return persistent ? localStorage : sessionStorage;
    }

    try {
        const saved = transcriptStorage().getItem(storageKey);
        restoreOpen = sessionStorage.getItem(openKey) === "true";
        if (saved !== null) {
            history.push(...decodeHistory(saved));
        } else {
            const legacy = JSON.parse(sessionStorage.getItem(legacyKey) || "null");
            if (legacy?.scope === scope && Array.isArray(legacy.history)) {
                history.push(...decodeHistory(JSON.stringify(legacy.history)));
                restoreOpen = legacy.open === true;
                transcriptStorage().setItem(storageKey, JSON.stringify(history));
                sessionStorage.removeItem(legacyKey);
            }
        }
    } catch {
        // The chat still works when storage is blocked by the browser.
    }

    function saveHistory() {
        try {
            transcriptStorage().setItem(storageKey, JSON.stringify(history));
        } catch {
            // Keep the live conversation usable if browser storage is full.
        }
    }



    const mascot = toggle.querySelector(".chapters-assistant-mascot");
    const walkImage = mascot.querySelector(".chapters-cat-walk img");
    const gestureImage = mascot.querySelector(".chapters-cat-gestures img");
    const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
    const hasHomeTrail = Boolean(document.querySelector("[data-home-cat-walker]"));
    let routineTimer;

    function scheduleRoutine(delay) {
        clearTimeout(routineTimer);
        if (hasHomeTrail || toggle.hidden || document.hidden || reducedMotion.matches ||
            !walkImage.naturalWidth || !gestureImage.naturalWidth) return;
        routineTimer = setTimeout(() => mascot.classList.add("is-performing"), delay);
    }

    function pauseRoutine() {
        clearTimeout(routineTimer);
        mascot.classList.remove("is-performing");
    }

    mascot.addEventListener("animationend", event => {
        if (event.animationName !== "chapters-cat-rest") return;
        mascot.classList.remove("is-performing");
        scheduleRoutine(6800);
    });

    for (const sprite of [walkImage, gestureImage]) {
        if (!sprite.complete) sprite.addEventListener("load", () => scheduleRoutine(450), { once: true });
    }
    scheduleRoutine(450);

    document.addEventListener("visibilitychange", () => {
        if (document.hidden) pauseRoutine();
        else scheduleRoutine(600);
    });
    reducedMotion.addEventListener("change", () => {
        if (reducedMotion.matches) pauseRoutine();
        else scheduleRoutine(600);
    });

    function setOpen(open, focus = true) {
        if (open) pauseRoutine();
        panel.hidden = !open;
        toggle.hidden = open;
        toggle.setAttribute("aria-expanded", String(open));
        if (focus) (open ? input : toggle).focus();
        if (open) log.scrollTop = log.scrollHeight;
        try {
            sessionStorage.setItem(openKey, String(open));
        } catch {
            // The chat can still open without saving the panel state.
        }
        if (!open) scheduleRoutine(2600);
    }

    function write(text, user = false) {
        const bubble = document.createElement("p");
        bubble.className = user ? "chapters-chat-bubble is-user" : "chapters-chat-bubble";
        bubble.dir = "auto";
        bubble.textContent = text;
        log.append(bubble);
        log.scrollTop = log.scrollHeight;
        return bubble;
    }

    function addCards(cards) {
        for (const card of cards) {
            if (!card || typeof card.title !== "string" || typeof card.url !== "string" || !card.url.startsWith("/")) continue;
            const path = new URL(card.url, location.origin);
            if (path.origin !== location.origin) continue;
            const row = document.createElement("div");
            row.className = "chapters-chat-card-row";
            const link = document.createElement("a");
            link.className = "chapters-chat-card";
            link.href = path.href;
            const title = document.createElement("strong");
            title.dir = "auto";
            title.textContent = card.title;
            link.append(title);
            for (const text of [card.details, card.description].filter(Boolean)) {
                const line = document.createElement("span");
                line.dir = "auto";
                line.textContent = text;
                link.append(line);
            }
            row.append(link);
            if (card.canAdd) {
                const add = document.createElement("button");
                add.type = "button";
                add.className = "chapters-chat-card-add";
                add.textContent = widget.dataset.addLabel;
                add.setAttribute("aria-label", widget.dataset.addLabel + " " + card.title);
                add.addEventListener("click", () => ask(widget.dataset.addMessage.replace("{product}", card.title)));
                row.append(add);
            }
            log.append(row);
        }
        log.scrollTop = log.scrollHeight;
    }


    function renderTurn(turn) {
        write(turn.text, turn.role === "user");
        if (Array.isArray(turn.cards)) addCards(turn.cards);
    }

    function appendTurn(turn) {
        history.push(turn);
        suggestions.hidden = true;
        renderTurn(turn);
        saveHistory();
    }

    function renderHistory() {
        log.replaceChildren(greeting.cloneNode(true));
        history.forEach(renderTurn);
        suggestions.hidden = history.length > 0;
    }

    function resetPending() {
        pendingRequest?.abort();
        pendingRequest = undefined;
        submit.disabled = false;
        widget.classList.remove("is-thinking");
    }

    renderHistory();
    if (persistent) {
        window.addEventListener("storage", event => {
            if (event.key !== storageKey || event.storageArea !== localStorage) return;
            try {
                if (event.newValue === null) resetPending();
                const updated = decodeHistory(event.newValue);
                history.splice(0, history.length, ...updated);
                if (!pendingRequest) renderHistory();
                else needsHistoryRender = true;
            } catch {
                // Ignore invalid browser storage.
            }
        });
    }

    function relevantPastQuestions(message, olderTurns) {
        const words = new Set((message.replace(/[أإآٱ]/g, "ا").toLowerCase().match(/[\p{L}\p{N}]{4,}/gu) || []));
        const recalling = /remember|what did i tell|بتتذكر|تتذكري|حكيتلك|قلتلك/.test(message.toLowerCase());
        return olderTurns.slice(-200).map(turn => {
            if (turn.role !== "user") return null;
            const priorWords = new Set((turn.text.replace(/[أإآٱ]/g, "ا").toLowerCase().match(/[\p{L}\p{N}]{4,}/gu) || []));
            let score = 0;
            for (const word of words) if (priorWords.has(word)) score++;
            if (recalling && /(?:قطتي|بستي|بسّتي|my cat|my kitten|اسمه|اسمها|ميزانيتي|my budget)/i.test(turn.text)) score += 2;
            return { text: turn.text, score };
        }).filter(item => item && item.score >= 2)
            .sort((left, right) => right.score - left.score)
            .slice(0, 3)
            .map(item => item.text);
    }

    async function ask(message) {
        if (!message || submit.disabled) return;
        const previous = history.slice(-12).map(({ role, text, cards }) => ({
            role,
            text: text.slice(0, 500),
            productIds: Array.isArray(cards) ? cards.map(card => card.productId).filter(Number.isInteger) : []
        }));
        const memories = relevantPastQuestions(message, history.slice(0, -12));
        appendTurn({ role: "user", text: message });
        input.value = "";
        submit.disabled = true;
        widget.classList.add("is-thinking");
        const waiting = write(widget.dataset.waiting);
        const request = new AbortController();
        pendingRequest = request;

        try {
            const response = await fetch(widget.dataset.endpoint, {
                method: "POST",
                credentials: "same-origin",
                signal: request.signal,
                headers: { "Content-Type": "application/json", "RequestVerificationToken": token },
                body: JSON.stringify({ message, language: widget.dataset.language, history: previous, memories })
            });
            const reply = await response.json();
            if (pendingRequest !== request) return;
            if (typeof reply.reply !== "string") throw new Error("Missing reply");
            waiting.remove();
            appendTurn({ role: "assistant", text: reply.reply, cards: Array.isArray(reply.cards) ? reply.cards : [] });

            if (Number.isInteger(reply.cartCount) && reply.cartCount >= 0) {
                document.querySelectorAll(".header-links .cart-qty").forEach(quantity => {
                    quantity.textContent = "(" + reply.cartCount + ")";
                });
            }

            if (typeof reply.updatedCartUrl === "string" && document.querySelector(".shopping-cart-page")) {
                const cartUrl = new URL(reply.updatedCartUrl, location.origin);
                if (cartUrl.origin === location.origin) {
                    if (Number.isInteger(reply.cartCount)) {
                        window.location.reload();
                        return;
                    }
                    await fetch(cartUrl, { cache: "no-store", signal: request.signal })
                        .then(response => response.ok ? response.text() : "")
                        .then(html => {
                            if (!html || pendingRequest !== request) return;
                            const updatedCart = new DOMParser().parseFromString(html, "text/html");
                            for (const selector of [".shopping-cart-page .coupon-box", ".shopping-cart-page .total-info"]) {
                                const current = document.querySelector(selector);
                                const updated = updatedCart.querySelector(selector);
                                if (current && updated) current.replaceWith(updated);
                            }
                        })
                        .catch(() => {
                            // The cart link in the reply can load the updated totals.
                        });
                }
            }
        } catch {
            if (pendingRequest !== request) return;
            waiting.remove();
            appendTurn({ role: "assistant", text: widget.dataset.error });
        } finally {
            if (pendingRequest === request) {
                pendingRequest = undefined;
                submit.disabled = false;
                widget.classList.remove("is-thinking");
                if (needsHistoryRender) {
                    needsHistoryRender = false;
                    renderHistory();
                }
                if (!panel.hidden) input.focus();
            }
        }
    }

    clear.addEventListener("click", () => {
        resetPending();
        needsHistoryRender = false;
        history.length = 0;
        try {
            transcriptStorage().removeItem(storageKey);
            const legacy = JSON.parse(sessionStorage.getItem(legacyKey) || "null");
            if (legacy?.scope === scope) sessionStorage.removeItem(legacyKey);
        } catch {
            // The current conversation is cleared even if browser storage is blocked.
        }
        renderHistory();
        input.value = "";
        input.focus();
    });


    toggle.addEventListener("click", () => setOpen(true));
    close.addEventListener("click", () => setOpen(false));
    panel.addEventListener("keydown", event => {
        if (event.key === "Escape") setOpen(false);
    });
    form.addEventListener("submit", event => {
        event.preventDefault();
        ask(input.value.trim());
    });
    widget.querySelectorAll(".chapters-chat-suggestions button").forEach(button =>
        button.addEventListener("click", () => ask(button.textContent.trim())));
    if (restoreOpen) setOpen(true, false);
})();
