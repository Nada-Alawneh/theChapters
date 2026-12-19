(() => {
    const home = document.querySelector("[data-chapters-home]");
    if (!home) return;

    const heroVideo = home.querySelector("[data-hero-video]");
    if (heroVideo && !matchMedia("(prefers-reduced-motion: reduce)").matches) {
        heroVideo.play().catch(() => {});
    }

    function initializeProductCarousel() {
        const section = home.querySelector("[data-product-carousel]");
        if (!section || !window.Swiper) return;

        const viewport = section.querySelector("[data-carousel-viewport]");
        const controls = section.querySelector("[data-carousel-controls]");
        const previous = section.querySelector("[data-carousel-prev]");
        const next = section.querySelector("[data-carousel-next]");
        const playback = section.querySelector("[data-carousel-playback]");
        const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
        const speed = 500;
        let isVisible = !("IntersectionObserver" in window);
        let autoPlay = true;

        const carousel = new window.Swiper(viewport, {
            slidesPerView: 1.35,
            spaceBetween: 12,
            speed: reducedMotion.matches ? 0 : speed,
            rewind: true,
            breakpoints: {
                520: { slidesPerView: 2.25, spaceBetween: 14 },
                760: { slidesPerView: 3.15, spaceBetween: 16 },
                1100: { slidesPerView: 4, spaceBetween: 18 }
            },
            navigation: { prevEl: previous, nextEl: next },
            a11y: {
                prevSlideMessage: previous.getAttribute("aria-label"),
                nextSlideMessage: next.getAttribute("aria-label")
            },
            autoplay: { enabled: false, delay: 3400, disableOnInteraction: false }
        });

        function syncPlayback() {
            controls.hidden = carousel.isLocked;
            playback.hidden = reducedMotion.matches;
            const shouldPlay = autoPlay && isVisible && !carousel.isLocked && !reducedMotion.matches &&
                !document.hidden && !viewport.matches(":hover, :focus-within");
            if (shouldPlay && !carousel.autoplay.running) {
                carousel.autoplay.start();
            } else if (!shouldPlay && carousel.autoplay.running) {
                carousel.autoplay.stop();
            }
        }

        playback.addEventListener("click", () => {
            autoPlay = !autoPlay;
            playback.textContent = autoPlay ? "Ⅱ" : "▶";
            playback.setAttribute("aria-label", autoPlay ? playback.dataset.pauseLabel : playback.dataset.playLabel);
            syncPlayback();
        });
        viewport.addEventListener("mouseenter", syncPlayback);
        viewport.addEventListener("mouseleave", syncPlayback);
        viewport.addEventListener("focusin", syncPlayback);
        viewport.addEventListener("focusout", () => requestAnimationFrame(syncPlayback));
        document.addEventListener("visibilitychange", syncPlayback);
        reducedMotion.addEventListener("change", () => {
            carousel.params.speed = reducedMotion.matches ? 0 : speed;
            syncPlayback();
        });
        carousel.on("lock unlock", syncPlayback);
        if ("IntersectionObserver" in window) {
            const visibility = new IntersectionObserver(([entry]) => {
                isVisible = entry.isIntersecting;
                syncPlayback();
            }, { threshold: .2 });
            visibility.observe(viewport);
        }
        syncPlayback();
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initializeProductCarousel, { once: true });
    } else {
        initializeProductCarousel();
    }

    const trail = home.querySelector("[data-home-paw-trail]");
    if (trail) {
        const walker = trail.querySelector("[data-home-cat-walker]");
        const sprite = walker.querySelector("img");
        const footprints = [...trail.querySelectorAll(".chapters-paw-mark")];
        const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
        const inlineDirection = document.documentElement.dir === "rtl" ? -1 : 1;
        let frame = 0;
        let lastDistance = 0;
        let placed = 0;

        function moveCat() {
            frame = 0;
            const availableScroll = Math.max(1, document.documentElement.scrollHeight - innerHeight);
            const progress = Math.min(1, Math.max(0, scrollY / availableScroll));
            const catHeight = walker.offsetHeight;
            const distance = progress * Math.max(0, trail.clientHeight - catHeight);
            const pawLine = distance - 3;
            const swaying = Math.cos(progress * (footprints.length - 1) * Math.PI) * 3 * inlineDirection;

            // Reveal prints only after the back of the cat has passed their position.
            while (placed < footprints.length && (progress === 1 || footprints[placed].offsetTop <= pawLine)) {
                footprints[placed++].classList.add("is-placed");
            }

            if (Math.abs(lastDistance - distance) > .1) {
                walker.dataset.heading = distance < lastDistance ? "up" : "down";
            }
            lastDistance = distance;
            walker.style.setProperty("--cat-travel-y", distance + "px");
            walker.style.setProperty("--cat-travel-x", swaying + "px");
            walker.style.setProperty("--cat-stride", (Math.floor(distance / 11) % 4) * -100 + "%");
        }

        function queueCatUpdate() {
            if (!frame && !walker.hidden) frame = requestAnimationFrame(moveCat);
        }

        function syncTrailMotion() {
            const walking = Boolean(sprite.naturalWidth) && !reducedMotion.matches;
            walker.hidden = !walking;
            trail.classList.toggle("is-tracking", walking);
            if (walking) queueCatUpdate();
            else if (frame) {
                cancelAnimationFrame(frame);
                frame = 0;
            }
        }

        window.addEventListener("scroll", queueCatUpdate, { passive: true });
        window.addEventListener("resize", queueCatUpdate, { passive: true });
        if ("ResizeObserver" in window) new ResizeObserver(queueCatUpdate).observe(trail);
        reducedMotion.addEventListener("change", syncTrailMotion);
        if (!sprite.complete) sprite.addEventListener("load", syncTrailMotion, { once: true });
        syncTrailMotion();
    }


    const trigger = home.querySelector("[data-home-chat]");
    const launcher = document.querySelector(".chapters-assistant-toggle");
    if (trigger && launcher) {
        trigger.hidden = false;
        trigger.addEventListener("click", () => launcher.click());
    }

    const album = home.querySelector("[data-qatayef-album]");
    if (album) {
        const featuredPhoto = album.querySelector("[data-qatayef-feature]");
        const thumbnails = [...album.querySelectorAll("[data-qatayef-photo]")];
        const playback = album.querySelector("[data-qatayef-playback]");
        const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
        let activePhoto = 0;
        let playbackTimer;

        function showPhoto(index) {
            if (activePhoto === index) return;

            thumbnails[activePhoto].setAttribute("aria-pressed", "false");
            activePhoto = index;
            const thumbnail = thumbnails[activePhoto];
            thumbnail.setAttribute("aria-pressed", "true");
            featuredPhoto.src = thumbnail.dataset.qatayefPhoto;
            featuredPhoto.alt = thumbnail.dataset.photoAlt;
            if (!reducedMotion.matches) {
                featuredPhoto.animate([{ opacity: .55, scale: "1.028" }, { opacity: 1, scale: "1" }],
                    { duration: 320, easing: "ease-out" });
            }
        }

        function nextPhoto() {
            showPhoto((activePhoto + 1) % thumbnails.length);
        }

        function pausePlayback() {
            clearInterval(playbackTimer);
            playbackTimer = undefined;
            playback.textContent = playback.dataset.playLabel;
            playback.setAttribute("aria-pressed", "false");
        }

        thumbnails.forEach((thumbnail, index) => {
            thumbnail.disabled = false;
            thumbnail.addEventListener("click", () => {
                pausePlayback();
                showPhoto(index);
            });
        });

        playback.hidden = false;
        playback.addEventListener("click", () => {
            if (playbackTimer) {
                pausePlayback();
                return;
            }

            nextPhoto();
            playbackTimer = setInterval(nextPhoto, 1800);
            playback.textContent = playback.dataset.pauseLabel;
            playback.setAttribute("aria-pressed", "true");
        });

        document.addEventListener("visibilitychange", () => {
            if (document.hidden) pausePlayback();
        });
    }

    const audio = new Audio();
    const status = home.querySelector(".chapters-audio-status");
    let activeButton;

    function stopSound() {
        audio.pause();
        if (activeButton) activeButton.setAttribute("aria-pressed", "false");
        activeButton = null;
    }

    audio.addEventListener("ended", stopSound);
    for (const button of home.querySelectorAll("[data-cat-sound]")) {
        button.hidden = false;
        button.addEventListener("click", async () => {
            const sameButton = activeButton === button;
            stopSound();
            status.hidden = true;
            if (sameButton) return;

            activeButton = button;
            button.setAttribute("aria-pressed", "true");
            audio.src = button.dataset.catSound;
            audio.volume = 0.45;
            try {
                await audio.play();
            } catch {
                if (activeButton !== button) return;
                stopSound();
                status.hidden = false;
                status.textContent = home.dataset.audioError;
            }
        });
    }

    if (!("IntersectionObserver" in window) || matchMedia("(prefers-reduced-motion: reduce)").matches) return;
    const reveal = new IntersectionObserver(entries => {
        for (const entry of entries) {
            if (!entry.isIntersecting) continue;
            entry.target.classList.add("chapters-home-revealed");
            reveal.unobserve(entry.target);
        }
    }, { threshold: 0.12 });
    home.querySelectorAll("[data-home-reveal]").forEach(section => reveal.observe(section));
})();

