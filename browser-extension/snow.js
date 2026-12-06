(() => {
    "use strict";

    const host = document.createElement("div");
    const shadow = host.attachShadow({ mode: "closed" });
    const canvas = document.createElement("canvas");
    const context = canvas.getContext("2d");
    if (!context) return;

    host.setAttribute("aria-hidden", "true");
    host.setAttribute("data-julehygge-overlay", "");
    host.style.cssText = "all:initial!important;position:fixed!important;inset:0!important;" +
        "display:block!important;pointer-events:none!important;z-index:2147483647!important;" +
        "filter:var(--julehygge-overlay-filter,none)!important;";
    canvas.style.cssText = "display:block;width:100%;height:100%;pointer-events:none;";
    shadow.append(canvas);

    const random = Math.random;
    const fullTurn = Math.PI * 2;
    const frameInterval = 50;
    const flakes = [];
    const scene = new ChristmasScene();
    async function loadArtwork(path) {
        const response = await fetch(chrome.runtime.getURL(path));
        if (!response.ok) throw new Error("Could not load " + path);
        return createImageBitmap(await response.blob());
    }

    Promise.all([loadArtwork("assets/santa.png"), loadArtwork("assets/reindeer-gallop.png")])
        .then(([sleigh, reindeer]) => { scene.santaArtwork = { sleigh, reindeer }; })
        .catch(error => console.warn("JuleHygge Snow:", error));
    Promise.all([
        loadArtwork("assets/children.png"),
        loadArtwork("assets/snowman.png"),
        loadArtwork("assets/children-walk.png"),
        loadArtwork("assets/child-green-walk.png")
    ])
        .then(([children, snowman, walk, greenWalk]) => {
            scene.snowmanArtwork = { children, snowman, walk, greenWalk };
        })
        .catch(error => console.warn("JuleHygge Snow:", error));
    const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
    let enabled = null;
    let animation = 0;
    let lastFrame = 0;
    let time = 0;
    let width = 0;
    let height = 0;
    let scale = 1;

    // Match the desktop theme's depth, fall speed, sway, opacity and crystal shapes.
    function newFlake(anywhere) {
        const depth = random();
        const crystal = depth > 0.8 && random() < 0.5;
        return {
            x: random() * (width + 100) - 50,
            y: anywhere ? random() * height : -10 - random() * 60,
            radius: (1 + depth * depth * 3.5) * (crystal ? 1.6 : 1),
            speed: 25 + depth * 55 + random() * 15,
            phase: random() * fullTurn,
            sway: 8 + random() * 20,
            swaySpeed: 0.5 + random() * 1.2,
            opacity: (110 + depth * 145) / 255,
            crystal,
            rotation: random() * fullTurn,
            spin: random() * 2 - 1
        };
    }

    function drawFlake(flake) {
        context.globalAlpha = flake.opacity;
        context.beginPath();
        if (flake.crystal) {
            for (let arm = 0; arm < 3; arm++) {
                const angle = flake.rotation + arm * Math.PI / 3;
                const dx = Math.cos(angle) * flake.radius;
                const dy = Math.sin(angle) * flake.radius;
                context.moveTo(flake.x - dx, flake.y - dy);
                context.lineTo(flake.x + dx, flake.y + dy);
            }
            context.stroke();
        } else {
            context.arc(flake.x, flake.y, flake.radius, 0, fullTurn);
            context.fill();
        }
    }

    function frame(now) {
        animation = requestAnimationFrame(frame);
        const elapsed = lastFrame ? now - lastFrame : frameInterval;
        if (elapsed < frameInterval - 1) return;
        lastFrame = now;
        const dt = Math.min(elapsed / 1000, 0.1);
        time += dt;
        const nextWidth = document.documentElement.clientWidth;
        const nextHeight = document.documentElement.clientHeight;
        const nextScale = Math.min(devicePixelRatio || 1, 2);
        if (nextWidth !== width || nextHeight !== height || nextScale !== scale) {
            width = nextWidth;
            height = nextHeight;
            scale = nextScale;
            scene.resize(width, height);
            canvas.width = Math.round(width * scale);
            canvas.height = Math.round(height * scale);
            context.setTransform(scale, 0, 0, scale, 0, 0);
            context.fillStyle = context.strokeStyle = "white";
            context.lineWidth = 0.9;
            flakes.length = 0;
        }

        const intensity = 1 + 0.25 * Math.sin(time * fullTurn / 190) +
            0.15 * Math.sin(time * fullTurn / 430);
        const target = Math.floor(260 * Math.min(2, width * height / (1920 * 1080)) * intensity);
        const seed = flakes.length === 0;
        while (flakes.length < target) flakes.push(newFlake(seed));

        context.globalAlpha = 1;
        context.clearRect(0, 0, width, height);
        scene.update(dt);
        scene.draw(context);
        context.fillStyle = context.strokeStyle = "white";
        context.lineWidth = 0.9;
        const wind = 10 * Math.sin(time / 17) + 6 * Math.sin(time / 7);
        for (let index = flakes.length - 1; index >= 0; index--) {
            const flake = flakes[index];
            flake.y += flake.speed * dt;
            flake.x += (wind * (0.4 + flake.radius / 4) +
                Math.cos(time * flake.swaySpeed + flake.phase) * flake.sway) * dt;
            flake.rotation += flake.spin * dt;
            if (flake.x < -60) flake.x += width + 120;
            else if (flake.x > width + 60) flake.x -= width + 120;
            if (scene.catchFlake(flake.x, flake.y, flake.radius) || flake.y > height + flake.radius) {
                if (flakes.length > target) flakes.splice(index, 1);
                else flakes[index] = newFlake(false);
            } else if (flake.y >= -flake.radius) {
                drawFlake(flake);
            }
        }
    }

    function snowVisible() {
        return enabled === true || (enabled === null && !reducedMotion.matches);
    }

    function update() {
        const visible = snowVisible();
        if (visible && !host.isConnected) document.documentElement.append(host);
        if (!visible) host.remove();
        if (visible && !document.hidden) {
            if (!animation) animation = requestAnimationFrame(frame);
        } else {
            cancelAnimationFrame(animation);
            animation = 0;
            lastFrame = 0;
        }
    }

    document.addEventListener("visibilitychange", update);
    reducedMotion.addEventListener("change", update);
    chrome.runtime.onMessage.addListener((message, sender, reply) => {
        if (message === "snow-status") {
            reply({ reducedMotion: reducedMotion.matches });
        }
        if (message === "launch-santa" && snowVisible()) {
            scene.launchSanta();
            reply(true);
        }
    });
    let receivedChange = false;
    chrome.storage.onChanged.addListener((changes, area) => {
        if (area !== "local" || !changes.enabled) return;
        receivedChange = true;
        enabled = changes.enabled.newValue ?? null;
        update();
    });
    chrome.storage.local.get({ enabled: null }).then(settings => {
        if (receivedChange) return;
        enabled = settings.enabled;
        update();
    });
})();
