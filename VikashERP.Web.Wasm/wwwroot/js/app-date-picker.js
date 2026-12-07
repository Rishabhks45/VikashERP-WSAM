(() => {
    const selector = "[data-date-panel]";
    const getTrigger = panel => document.querySelector(`[data-date-trigger][popovertarget="${CSS.escape(panel.id)}"]`);
    const days = panel => [...panel.querySelectorAll("[data-date-day]:not(:disabled)")];
    function position(panel) {
        const trigger = getTrigger(panel);
        if (!trigger) return;
        const rect = trigger.getBoundingClientRect();
        const edge = 8;
        const gap = 4;
        const width = Math.max(0, Math.min(288, innerWidth - 2 * edge));
        const below = innerHeight - rect.bottom - gap - edge;
        const above = rect.top - gap - edge;
        const flip = below < panel.scrollHeight && above > below;
        panel.style.width = width + "px";
        panel.style.maxHeight = Math.max(0, flip ? above : below) + "px";
        panel.style.left = Math.max(edge, Math.min(rect.left, innerWidth - width - edge)) + "px";
        panel.style.top = (flip ? rect.top - gap - panel.offsetHeight : rect.bottom + gap) + "px";
    }

    document.addEventListener("beforetoggle", event => {
        const panel = event.target;
        if (!panel.matches?.(selector)) return;
        const trigger = getTrigger(panel);
        trigger?.setAttribute("aria-expanded", String(event.newState === "open"));
        if (event.newState === "closed" && panel.contains(document.activeElement))
            trigger?.focus({ preventScroll: true });
    }, true);

    document.addEventListener("toggle", event => {
        const panel = event.target;
        if (event.newState !== "open" || !panel.matches?.(selector)) return;
        position(panel);
        const choices = days(panel);
        (choices.find(day => day.getAttribute("aria-pressed") === "true") ??
            choices.find(day => day.getAttribute("aria-current") === "date") ?? choices[0])?.focus({ preventScroll: true });
    }, true);

    document.addEventListener("click", event => {
        const button = event.target.closest?.("[data-date-commit]:not(:disabled)");
        if (button) button.closest(selector)?.hidePopover();
        else {
            const panel = event.target.closest?.(selector);
            if (panel) requestAnimationFrame(() => position(panel));
        }
    });

    document.addEventListener("keydown", event => {
        const current = event.target.closest?.("[data-date-day]");
        if (!current) return;
        const choices = days(current.closest(selector));
        const start = Number(current.dataset.day);
        const delta = { ArrowLeft: -1, ArrowRight: 1, ArrowUp: -7, ArrowDown: 7 }[event.key];
        if (typeof delta === "number") {
            event.preventDefault();
            choices.find(day => Number(day.dataset.day) === start + delta)?.focus();
        } else if (event.key === "Home" || event.key === "End") {
            event.preventDefault();
            (event.key === "Home" ? choices[0] : choices.at(-1))?.focus();
        }
    });

    const reposition = () => document.querySelectorAll(selector + ":popover-open").forEach(position);
    addEventListener("resize", reposition);
    addEventListener("scroll", event => {
        if (!event.target.matches?.(selector)) reposition();
    }, true);
})();
