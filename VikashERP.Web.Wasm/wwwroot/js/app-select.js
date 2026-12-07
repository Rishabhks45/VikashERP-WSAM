(() => {
    const triggerSelector = "[data-app-select-trigger]";
    const panelSelector = "[data-app-select-panel]";
    const openSelector = panelSelector + ":popover-open";
    const getPanel = trigger => document.getElementById(trigger.getAttribute("popovertarget"));
    const getTrigger = panel => document.getElementById(panel.getAttribute("aria-labelledby"));
    const options = panel => Array.from(panel.querySelectorAll("[data-app-select-option]:not(:disabled):not([hidden])"));

    const search = panel => panel.querySelector("[data-app-select-search]");

    function filter(panel, value) {
        const words = value.toLocaleLowerCase().trim().split(/\s+/).filter(Boolean);
        let found = false;
        for (const option of panel.querySelectorAll("[data-app-select-option]")) {
            const label = (option.textContent + " " + (option.getAttribute("data-app-select-search-text") ?? "")).toLocaleLowerCase();
            option.hidden = !words.every(word => label.includes(word));
            found ||= !option.hidden;
        }
        const empty = panel.querySelector("[data-app-select-empty]");
        if (empty) empty.hidden = found || !words.length;
        panel.scrollTop = 0;
    }

    document.addEventListener("input", event => {
        if (!event.target.matches?.("[data-app-select-search]")) return;
        const panel = event.target.closest(openSelector);
        if (panel) filter(panel, event.target.value);
    });

    function position(panel, trigger) {
        const rect = trigger.getBoundingClientRect();
        const gap = 4;
        const edge = 8;
        const below = innerHeight - rect.bottom - gap - edge;
        const above = rect.top - gap - edge;
        const useAbove = below < 160 && above > below;
        const width = Math.min(Math.max(rect.width, 168), innerWidth - edge * 2);
        panel.style.width = width + "px";
        panel.style.maxHeight = Math.max(0, Math.min(256, useAbove ? above : below)) + "px";
        panel.style.left = Math.max(edge, Math.min(rect.left, innerWidth - width - edge)) + "px";
        panel.style.top = (useAbove ? Math.max(edge, rect.top - gap - panel.offsetHeight) : rect.bottom + gap) + "px";
    }

    document.addEventListener("beforetoggle", event => {
        const panel = event.target;
        if (!panel.matches?.(panelSelector)) return;
        const trigger = getTrigger(panel);
        if (!trigger) return;
        const opening = event.newState === "open";
        trigger.setAttribute("aria-expanded", String(opening));
        if (!opening && panel.contains(document.activeElement)) trigger.focus({ preventScroll: true });
    }, true);

    document.addEventListener("toggle", event => {
        const panel = event.target;
        if (event.newState !== "open" || !panel.matches?.(panelSelector)) return;
        const trigger = getTrigger(panel);
        if (!trigger) return;
        const input = search(panel);
        if (input) {
            input.value = "";
            filter(panel, "");
        }
        position(panel, trigger);
        if (input) {
            delete panel.dataset.focus;
            input.focus({ preventScroll: true });
            return;
        }
        const choices = options(panel);
        const focus = panel.dataset.focus;
        delete panel.dataset.focus;
        const target = focus === "last" ? choices.at(-1) :
            focus === "first" ? choices[0] : choices.find(option => option.getAttribute("aria-pressed") === "true") ?? choices[0];
        target?.focus();
    }, true);

    document.addEventListener("click", event => {
        const option = event.target.closest?.("[data-app-select-option]:not(:disabled)");
        if (option) option.closest(openSelector)?.hidePopover();
    });

    document.addEventListener("keydown", event => {
        const trigger = event.target.closest?.(triggerSelector);
        const panel = event.target.closest?.(openSelector);
        if (trigger && ["ArrowDown", "ArrowUp", "Home", "End"].includes(event.key)) {
            const target = getPanel(trigger);
            if (!target) return;
            event.preventDefault();
            const last = event.key === "End" || event.key === "ArrowUp";
            if (target.matches(openSelector)) {
                const choices = options(target);
                (last ? choices.at(-1) : choices[0])?.focus();
            } else {
                target.dataset.focus = last ? "last" : "first";
                target.showPopover();
            }
        } else if (panel) {
            const choices = options(panel);
            const index = choices.indexOf(document.activeElement);
            const inSearch = document.activeElement === search(panel);
            if (inSearch && (event.key === "Home" || event.key === "End")) return;
            if (inSearch && event.key === "Enter") {
                event.preventDefault();
                choices[0]?.click();
                return;
            }
            switch (event.key) {
                case "ArrowDown": event.preventDefault(); choices[(index + 1) % choices.length]?.focus(); break;
                case "ArrowUp": event.preventDefault(); (index < 0 ? choices.at(-1) : choices[(index + choices.length - 1) % choices.length])?.focus(); break;
                case "Home": event.preventDefault(); choices[0]?.focus(); break;
                case "End": event.preventDefault(); choices.at(-1)?.focus(); break;
                case "Tab": panel.hidePopover(); break;
                default: break;
            }
        }
    });

    function reposition() {
        for (const panel of document.querySelectorAll(openSelector)) {
            const trigger = getTrigger(panel);
            if (trigger) position(panel, trigger);
        }
    }
    addEventListener("resize", reposition);
    addEventListener("scroll", event => {
        if (!event.target.matches?.(panelSelector)) reposition();
    }, true);
})();
