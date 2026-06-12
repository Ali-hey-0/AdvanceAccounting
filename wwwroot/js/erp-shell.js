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

    function normalizeHexColor(hexColor) {
        const normalized = hexColor
            .replace("#", "")
            .slice(0, 6);
        const expanded = normalized.length === 3
            ? normalized
                .split("")
                .map(character => character + character)
                .join("")
            : normalized;

        return `#${expanded.toLowerCase()}`;
    }

    function hexToRgb(hexColor) {
        const normalized = normalizeHexColor(hexColor).slice(1);

        return {
            red: parseInt(normalized.slice(0, 2), 16),
            green: parseInt(normalized.slice(2, 4), 16),
            blue: parseInt(normalized.slice(4, 6), 16)
        };
    }

    function rgbToHex(color) {
        const channel = value =>
            Math.max(0, Math.min(255, Math.round(value)))
                .toString(16)
                .padStart(2, "0");

        return `#${channel(color.red)}${channel(color.green)}${channel(color.blue)}`;
    }

    function blendColors(foreground, background, weight) {
        const foregroundRgb = hexToRgb(foreground);
        const backgroundRgb = hexToRgb(background);
        const normalizedWeight =
            Math.max(0, Math.min(1, weight));

        return rgbToHex({
            red:
                (foregroundRgb.red * normalizedWeight) +
                (backgroundRgb.red * (1 - normalizedWeight)),
            green:
                (foregroundRgb.green * normalizedWeight) +
                (backgroundRgb.green * (1 - normalizedWeight)),
            blue:
                (foregroundRgb.blue * normalizedWeight) +
                (backgroundRgb.blue * (1 - normalizedWeight))
        });
    }

    function getContrastRatio(foreground, background) {
        const foregroundLuminance =
            getColorLuminance(foreground);
        const backgroundLuminance =
            getColorLuminance(background);
        const lighter = Math.max(
            foregroundLuminance,
            backgroundLuminance);
        const darker = Math.min(
            foregroundLuminance,
            backgroundLuminance);

        return (lighter + 0.05) / (darker + 0.05);
    }

    function ensureReadableText(
        preferredColor,
        backgrounds,
        minimumRatio = 4.5) {
        const preferred = normalizeHexColor(preferredColor);
        const candidates = [
            preferred,
            "#0f172a",
            "#f8fafc",
            "#000000",
            "#ffffff"
        ].map(color => ({
            color,
            ratio: Math.min(
                ...backgrounds.map(background =>
                    getContrastRatio(color, background)))
        }));
        const preferredCandidate = candidates.find(
            candidate =>
                candidate.color === preferred &&
                candidate.ratio >= minimumRatio);

        return (preferredCandidate ??
            candidates.sort(
                (left, right) => right.ratio - left.ratio)[0]).color;
    }

    function createMutedText(textColor, surfaceColor) {
        for (const weight of [0.72, 0.8, 0.88, 1]) {
            const candidate = blendColors(
                textColor,
                surfaceColor,
                weight);

            if (getContrastRatio(candidate, surfaceColor) >= 4.5) {
                return candidate;
            }
        }

        return textColor;
    }

    function configureNumericInput(input) {
        if (!(input instanceof HTMLInputElement) ||
            input.type !== "number") {
            return;
        }

        const step = input.getAttribute("step");
        const isInteger =
            step !== null &&
            step !== "any" &&
            Number.isFinite(Number(step)) &&
            Number(step) > 0 &&
            Number(step) % 1 === 0;
        const mode = isInteger ? "integer" : "decimal";

        input.inputMode = isInteger ? "numeric" : "decimal";
        input.pattern = isInteger
            ? "[0-9]*"
            : "[0-9]*([.][0-9]*)?";
        input.dataset.numericInput = mode;
    }

    function configureBarcodeInput(input) {
        if (!(input instanceof HTMLInputElement) &&
            !(input instanceof HTMLTextAreaElement)) {
            return;
        }

        input.inputMode = "numeric";
        input.dataset.barcodeInput = "true";
    }

    function configureNumericInputs(root) {
        if (root instanceof HTMLInputElement) {
            configureNumericInput(root);
        }

        root.querySelectorAll?.('input[type="number"]')
            .forEach(configureNumericInput);
        root.querySelectorAll?.('[data-barcode-input="true"]')
            .forEach(configureBarcodeInput);
    }

    function isGuardedNumericInput(element) {
        return element instanceof HTMLInputElement &&
            Boolean(element.dataset.numericInput);
    }

    function isBarcodeInput(element) {
        return (
            element instanceof HTMLInputElement ||
            element instanceof HTMLTextAreaElement) &&
            element.dataset.barcodeInput === "true";
    }

    function isValidNumericText(value, mode) {
        return mode === "integer"
            ? /^[0-9]*$/.test(value)
            : /^[0-9]*(?:[.][0-9]*)?$/.test(value);
    }

    function normalizeDecimalText(value) {
        return value.replaceAll(",", ".");
    }

    function sanitizeBarcodeText(value) {
        return value
            .replace(/\r\n/g, "\n")
            .replace(/[^\d\n]/g, "")
            .replace(/\n{2,}/g, "\n");
    }

    function replaceSelectedText(control, value) {
        const start = control.selectionStart ?? control.value.length;
        const end = control.selectionEnd ?? control.value.length;
        control.setRangeText(value, start, end, "end");
        control.dispatchEvent(
            new Event("input", { bubbles: true }));
    }

    function installNumericInputGuard() {
        if (numericInputGuardInitialized) {
            return;
        }

        numericInputGuardInitialized = true;
        configureNumericInputs(document);

        document.addEventListener("keydown", event => {
            const input = event.target;

            if (isBarcodeInput(input)) {
                if (event.key.length === 1 &&
                    !/^[0-9]$/.test(event.key)) {
                    event.preventDefault();
                }

                return;
            }

            if (!isGuardedNumericInput(input)) {
                return;
            }

            if (["e", "E", "+", "-"].includes(event.key) ||
                (input.dataset.numericInput === "integer" &&
                    [".", ","].includes(event.key)) ||
                ([ ".", "," ].includes(event.key) &&
                    /[.,]/.test(input.value))) {
                event.preventDefault();
            }
        }, true);

        document.addEventListener("beforeinput", event => {
            const input = event.target;

            if (!event.data) {
                return;
            }

            if (isBarcodeInput(input)) {
                if (!/^[0-9]+$/.test(event.data)) {
                    event.preventDefault();
                }

                return;
            }

            if (!isGuardedNumericInput(input)) {
                return;
            }

            const normalized = normalizeDecimalText(event.data);

            if (!isValidNumericText(
                    normalized,
                    input.dataset.numericInput)) {
                event.preventDefault();
            }
        }, true);

        document.addEventListener("paste", event => {
            const input = event.target;
            const pastedText =
                event.clipboardData?.getData("text") ?? "";

            if (isBarcodeInput(input)) {
                event.preventDefault();
                replaceSelectedText(
                    input,
                    sanitizeBarcodeText(pastedText));
                return;
            }

            if (!isGuardedNumericInput(input)) {
                return;
            }

            const normalized = normalizeDecimalText(
                pastedText.trim());

            if (!isValidNumericText(
                    normalized,
                    input.dataset.numericInput)) {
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

            const backgroundColor =
                normalizeHexColor(normalizedTheme.bgColor);
            const surfaceColor =
                normalizeHexColor(normalizedTheme.surfaceColor);
            const primaryColor =
                normalizeHexColor(normalizedTheme.primaryColor);
            const textColor = ensureReadableText(
                normalizedTheme.textColor,
                [backgroundColor, surfaceColor]);
            const mutedColor = createMutedText(
                textColor,
                surfaceColor);
            const onPrimaryColor = ensureReadableText(
                "#ffffff",
                [primaryColor]);
            const accentTextColor = ensureReadableText(
                primaryColor,
                [surfaceColor]);
            const borderColor = blendColors(
                textColor,
                surfaceColor,
                0.24);
            const sidebarColor = blendColors(
                primaryColor,
                "#020617",
                0.16);
            const sidebarTextColor = ensureReadableText(
                "#f8fafc",
                [sidebarColor]);
            const sidebarMutedColor = createMutedText(
                sidebarTextColor,
                sidebarColor);

            const styleId = "advanced-accounting-theme";
            let styleElement = document.getElementById(styleId);

            if (!styleElement) {
                styleElement = document.createElement("style");
                styleElement.id = styleId;
                document.head.appendChild(styleElement);
            }

            styleElement.textContent = `
                :root {
                    --app-primary: ${primaryColor};
                    --app-bg: ${backgroundColor};
                    --app-surface: ${surfaceColor};
                    --app-text: ${textColor};
                    --app-muted: ${mutedColor};
                    --app-on-primary: ${onPrimaryColor};
                    --app-accent-text: ${accentTextColor};
                    --app-border: ${borderColor};
                    --app-primary-soft: color-mix(
                        in srgb,
                        var(--app-primary) 13%,
                        var(--app-surface));
                    --app-surface-elevated: color-mix(
                        in srgb,
                        var(--app-surface) 94%,
                        var(--app-text));
                    --app-sidebar-bg: ${sidebarColor};
                    --app-sidebar-text: ${sidebarTextColor};
                    --app-sidebar-muted: ${sidebarMutedColor};
                }
            `;

            document.documentElement.dataset.theme =
                normalizedTheme.id;
            document.documentElement.style.colorScheme =
                getColorLuminance(backgroundColor) < 0.35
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

        async copyText(value) {
            if (!value) {
                return;
            }

            if (navigator.clipboard?.writeText) {
                await navigator.clipboard.writeText(value);
                return;
            }

            const textArea = document.createElement("textarea");
            textArea.value = value;
            textArea.style.position = "fixed";
            textArea.style.opacity = "0";
            document.body.appendChild(textArea);
            textArea.select();
            document.execCommand("copy");
            textArea.remove();
        },

        async resetRestoredInput(element) {
            if (!element) {
                return;
            }

            for (const delay of [0, 60, 240]) {
                await new Promise(resolve =>
                    window.setTimeout(resolve, delay));
                element.value = "";
                element.dispatchEvent(
                    new Event("input", { bubbles: true }));
            }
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
