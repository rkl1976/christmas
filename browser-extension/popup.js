const status = document.getElementById("status");
const toggle = document.getElementById("toggle");
const santa = document.getElementById("santa");

async function refresh() {
    const [tab] = await chrome.tabs.query({ active: true, currentWindow: true });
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
