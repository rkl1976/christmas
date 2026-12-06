const status = document.getElementById("status");
const toggle = document.getElementById("toggle");
const santa = document.getElementById("santa");
const darkMode = document.getElementById("dark-mode");
const darkModeStatus = document.getElementById("dark-mode-status");

async function updateDarkMode(tabId, message) {
    darkMode.disabled = true;
    const result = await chrome.tabs.sendMessage(tabId, message).catch(() => null);
    if (!result) {
        if (message !== "dark-mode-status") {
            darkModeStatus.textContent = "Could not change dark mode. Try reloading this page.";
            darkModeStatus.hidden = false;
        }
        return;
    }
    darkModeStatus.hidden = true;
    darkMode.setAttribute("aria-pressed", String(result.enabled));
    darkMode.textContent = result.enabled ? "Turn off site dark mode" : "Turn on site dark mode";
    darkMode.onclick = () => updateDarkMode(tabId, { type: "set-dark-mode", enabled: !result.enabled });
    darkMode.disabled = false;
}

async function refresh() {
    const [tab] = await chrome.tabs.query({ active: true, currentWindow: true });
    if (!tab?.id) return;
    const { enabled } = await chrome.storage.local.get({ enabled: null });
    const page = await chrome.tabs.sendMessage(tab.id, "snow-status").catch(() => null);
    const running = enabled ?? (page ? !page.reducedMotion : false);
    status.textContent = !page
        ? "Snow is unavailable on this tab. Try reloading a regular web page."
        : running ? "Snow is on."
        : enabled === null && page.reducedMotion ? "Snow is paused by your reduced motion setting."
        : "Snow is off.";
    toggle.textContent = running ? "Turn snow off" : "Turn snow on";
    toggle.onclick = async () => {
        await chrome.storage.local.set({ enabled: !running });
        await refresh();
    };
    toggle.disabled = false;
    santa.disabled = !page || !running;
    santa.onclick = async () => {
        if (await chrome.tabs.sendMessage(tab.id, "launch-santa").catch(() => false)) window.close();
    };
}

refresh().catch(() => { status.textContent = "Could not read the snow setting."; });
chrome.tabs.query({ active: true, currentWindow: true }).then(([tab]) => {
    if (tab?.id) return updateDarkMode(tab.id, "dark-mode-status");
}).catch(() => {});
