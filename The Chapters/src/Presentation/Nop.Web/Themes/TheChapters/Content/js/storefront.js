(() => {
    const storefront = document.querySelector("[data-chapters-wishlist]");
    if (!storefront) return;

    const saved = new Set(storefront.dataset.chaptersWishlist.split(",").filter(Boolean));
    const wishlistSelector = "button[data-chapters-product][data-chapters-wishlist-url]";

    function updateWishlistIcons(container) {
        const buttons = container.matches?.(wishlistSelector)
            ? [container] : container.querySelectorAll(wishlistSelector);
        for (const button of buttons) {
            const active = saved.has(button.dataset.chaptersProduct);
            button.classList.toggle("is-saved", active);
            button.dataset.saved = String(active);
        }
    }

    updateWishlistIcons(storefront);
    const observer = new MutationObserver(records => {
        for (const record of records)
            for (const node of record.addedNodes)
                if (node.nodeType === Node.ELEMENT_NODE) updateWishlistIcons(node);
    });
    observer.observe(storefront, { childList: true, subtree: true });

    function listenForSavedProducts() {
        if (!window.jQuery) return;

        window.jQuery(document).on("ajaxSuccess", (_event, xhr, options) => {
            const response = xhr.responseJSON;
            if (!response?.success || !response.updatetopwishlistsectionhtml) return;

            const request = new URL(options.url, location.href);
            for (const button of storefront.querySelectorAll(wishlistSelector)) {
                const target = new URL(button.dataset.chaptersWishlistUrl, location.href);
                if (request.pathname === target.pathname && request.origin === target.origin)
                    saved.add(button.dataset.chaptersProduct);
            }
            updateWishlistIcons(storefront);
        });
    }

    if (document.readyState === "loading")
        document.addEventListener("DOMContentLoaded", listenForSavedProducts, { once: true });
    else
        listenForSavedProducts();
})();

document.addEventListener("click", event => {
    const button = event.target.closest?.(".chapters-cat-reaction");
    if (!button || button.disabled || !window.jQuery) return;

    const status = button.parentElement.querySelector("[data-reaction-result]");
    const postData = { productReviewId: button.dataset.reviewId, washelpful: true };
    addAntiForgeryToken(postData);
    button.disabled = true;
    button.classList.add("is-reacting");
    window.setTimeout(() => button.classList.remove("is-reacting"), 350);
    new Audio(button.dataset.meowUrl).play().catch(() => {});

    window.jQuery.post(button.dataset.voteUrl, postData)
        .done(data => {
            button.querySelector("[data-reaction-count]").textContent = data.TotalYes;
            status.textContent = data.Result;
        })
        .fail(() => { status.textContent = button.dataset.voteError; })
        .always(() => { button.disabled = false; });
});
