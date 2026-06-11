(() => {
    const outsideClickHandlers = new Map();
    const commandPaletteHandlers = new Map();
    let numericInputGuardInitialized = false;
    let numericInputObserver = null;

    function createRegistrationId(prefix) {
        const randomValue =
            globalThis.crypto?.randomUUID?.() ??
            `${Date.now()}-${Math.random().toString(16).slice(2)}`;

        return `${prefix}-${randomValue}`;
    }

    function getColorLuminance(hexColor) {
        const normalized = hexColor
            .replace("#", "")
            .slice(0, 6);
        const expanded = normalized.length === 3
            ? normalized
                .split("")
                .map(character => character + character)
                .join("")
            : normalized;
        const channels = [0, 2, 4].map(index =>
            parseInt(expanded.slice(index, index + 2), 16) / 255);
        const linearChannels = channels.map(channel =>
            channel <= 0.03928
                ? channel / 12.92
                : Math.pow((channel + 0.055) / 1.055, 2.4));

        return (
            (0.2126 * linearChannels[0]) +
            (0.7152 * linearChannels[1]) +
            (0.0722 * linearChannels[2]));
    }

    function configureNumericInput(input) {
        if (!(input instanceof HTMLInputElement) ||
            input.type !== "number") {
            return;
        }

        input.inputMode = "decimal";
        input.pattern = "[0-9]*([.][0-9]*)?";
        input.dataset.numericInput = "decimal";
    }

    function configureNumericInputs(root) {
        if (root instanceof HTMLInputElement) {
            configureNumericInput(root);
        }

        root.querySelectorAll?.('input[type="number"]')
            .forEach(configureNumericInput);
    }

    function installNumericInputGuard() {
        if (numericInputGuardInitialized) {
            return;
        }

        numericInputGuardInitialized = true;
        configureNumericInputs(document);

        document.addEventListener("keydown", event => {
            const input = event.target;

            if (!(input instanceof HTMLInputElement) ||
                input.dataset.numericInput !== "decimal") {
                return;
            }

            if (["e", "E", "+", "-"].includes(event.key)) {
                event.preventDefault();
            }
        }, true);

        document.addEventListener("beforeinput", event => {
            const input = event.target;

            if (!(input instanceof HTMLInputElement) ||
                input.dataset.numericInput !== "decimal" ||
                !event.data) {
                return;
            }

            if (!/^[0-9.,]+$/.test(event.data)) {
                event.preventDefault();
            }
        }, true);

        numericInputObserver = new MutationObserver(mutations => {
            for (const mutation of mutations) {
                for (const node of mutation.addedNodes) {
                    if (node instanceof Element) {
                        configureNumericInputs(node);
                    }
                }
            }
        });
        numericInputObserver.observe(
            document.documentElement,
            {
                childList: true,
                subtree: true
            });
    }

    window.erpShell = {
        applyTheme(theme) {
            const normalizedTheme = theme
                ? {
                    id: theme.id ?? theme.Id,
                    primaryColor:
                        theme.primaryColor ?? theme.PrimaryColor,
                    bgColor: theme.bgColor ?? theme.BgColor,
                    surfaceColor:
                        theme.surfaceColor ?? theme.SurfaceColor,
                    textColor: theme.textColor ?? theme.TextColor
                }
                : null;

            if (!normalizedTheme ||
                !normalizedTheme.id ||
                !normalizedTheme.primaryColor ||
                !normalizedTheme.bgColor ||
                !normalizedTheme.surfaceColor ||
                !normalizedTheme.textColor) {
                throw new Error("The theme definition is incomplete.");
            }

            const styleId = "advanced-accounting-theme";
            let styleElement = document.getElementById(styleId);

            if (!styleElement) {
                styleElement = document.createElement("style");
                styleElement.id = styleId;
                document.head.appendChild(styleElement);
            }

            styleElement.textContent = `
                :root {
                    --app-primary: ${normalizedTheme.primaryColor};
                    --app-bg: ${normalizedTheme.bgColor};
                    --app-surface: ${normalizedTheme.surfaceColor};
                    --app-text: ${normalizedTheme.textColor};
                    --app-muted: color-mix(
                        in srgb,
                        var(--app-text) 58%,
                        transparent);
                    --app-border: color-mix(
                        in srgb,
                        var(--app-text) 15%,
                        transparent);
                    --app-primary-soft: color-mix(
                        in srgb,
                        var(--app-primary) 13%,
                        var(--app-surface));
                    --app-surface-elevated: color-mix(
                        in srgb,
                        var(--app-surface) 94%,
                        var(--app-text));
                    --app-sidebar-bg: color-mix(
                        in srgb,
                        var(--app-bg) 64%,
                        #020617);
                }
            `;

            document.documentElement.dataset.theme =
                normalizedTheme.id;
            document.documentElement.style.colorScheme =
                getColorLuminance(normalizedTheme.bgColor) < 0.35
                    ? "dark"
                    : "light";
        },

        registerOutsideClick(element, dotNetReference, methodName) {
            const registrationId = createRegistrationId("outside");
            const handler = event => {
                if (!element || element.contains(event.target)) {
                    return;
                }

                dotNetReference.invokeMethodAsync(methodName);
            };

            document.addEventListener("pointerdown", handler, true);
            outsideClickHandlers.set(registrationId, handler);
            return registrationId;
        },

        unregisterOutsideClick(registrationId) {
            const handler = outsideClickHandlers.get(registrationId);

            if (!handler) {
                return;
            }

            document.removeEventListener("pointerdown", handler, true);
            outsideClickHandlers.delete(registrationId);
        },

        registerCommandPalette(dotNetReference) {
            const registrationId = createRegistrationId("palette");
            const handler = event => {
                const key = event.key?.toLowerCase();

                if ((event.ctrlKey || event.metaKey) && key === "k") {
                    event.preventDefault();
                    dotNetReference.invokeMethodAsync(
                        "OpenFromShortcutAsync");
                }
            };

            window.addEventListener("keydown", handler, true);
            commandPaletteHandlers.set(registrationId, handler);
            return registrationId;
        },

        unregisterCommandPalette(registrationId) {
            const handler =
                commandPaletteHandlers.get(registrationId);

            if (!handler) {
                return;
            }

            window.removeEventListener("keydown", handler, true);
            commandPaletteHandlers.delete(registrationId);
        },

        focusElement(element) {
            window.requestAnimationFrame(() => {
                element?.focus();
            });
        },

        initializeInputGuards() {
            installNumericInputGuard();
        }
    };

    if (document.readyState === "loading") {
        document.addEventListener(
            "DOMContentLoaded",
            installNumericInputGuard,
            { once: true });
    } else {
        installNumericInputGuard();
    }
})();
