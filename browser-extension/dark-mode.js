(() => {
    "use strict";

    const key = "darkMode:" + location.origin;
    const attribute = "data-julehygge-dark";
    let enabled = false;
    let receivedChange = false;

    function apply(value) {
        enabled = value === true;
        if (document.documentElement) {
            document.documentElement.toggleAttribute(attribute, enabled);
        }
    }

    const ready = chrome.storage.local.get({ [key]: false }).then(settings => {
        if (!receivedChange) apply(settings[key]);
    });

    if (!document.documentElement) {
        document.addEventListener("DOMContentLoaded", () => apply(enabled), { once: true });
    }

    chrome.storage.onChanged.addListener((changes, area) => {
        if (area !== "local" || !Object.hasOwn(changes, key)) return;
        receivedChange = true;
        apply(changes[key].newValue);
    });

    chrome.runtime.onMessage.addListener((message, sender, reply) => {
        if (message !== "dark-mode-status" && message?.type !== "set-dark-mode") return;
        ready.then(async () => {
            if (message?.type === "set-dark-mode") {
                if (message.enabled === true) await chrome.storage.local.set({ [key]: true });
                else await chrome.storage.local.remove(key);
                apply(message.enabled);
            }
            reply({ enabled });
        }).catch(() => reply(null));
        return true;
    });
})();
