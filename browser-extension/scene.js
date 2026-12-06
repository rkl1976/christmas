"use strict";

class ChristmasScene {
    constructor() {
        this.width = 0;
        this.height = 0;
        this.pile = [];
        this.time = 0;
        this.site = 0.18 + Math.random() * 0.64;
        this.previousSite = this.site;
        this.buildTime = 0;
        this.relocating = false;
        this.walkDuration = 0;
        this.children = Array.from({ length: 3 }, (_, i) => ({
            x: null, stride: i * 2, direction: i === 0 ? 1 : -1
        }));
        this.nextSanta = 35;
        this.santa = null;
        this.santaArtwork = null;
        this.snowmanArtwork = null;
        this.plow = null;
        this.direction = 1;
    }

    resize(width, height) {
        const old = this.pile;
        const count = Math.max(1, Math.ceil(width / 8));
        this.pile = Array.from({ length: count }, (_, index) =>
            old[Math.floor(index * old.length / count)] || 0);
        this.width = width;
        this.height = height;
        for (const child of this.children) child.x = null;
    }

    column(x) {
        return Math.max(0, Math.min(this.pile.length - 1, Math.floor(x / 8)));
    }

    ground(x) {
        return this.height - this.pile[this.column(x)];
    }

    catchFlake(x, y, radius) {
        if (x < 0 || x >= this.width || y + radius < this.ground(x)) return false;
        const column = this.column(x);
        for (let offset = -1; offset <= 1; offset++) {
            const index = column + offset;
            if (index >= 0 && index < this.pile.length) {
                this.pile[index] = Math.min(29, this.pile[index] + radius * (offset ? 0.04 : 0.12));
            }
        }
        return true;
    }

    update(dt) {
        this.frameTime = dt;
        this.time += dt;
        this.buildTime += dt;
        if (this.relocating && this.buildTime >= this.walkDuration) {
            this.relocating = false;
            this.buildTime = 0;
        }
        if (!this.santa && this.time >= this.nextSanta) this.launchSanta();
        if (this.santa) {
            this.santa.x += 115 * dt;
            if (this.santa.x > this.width + this.santaWidth / 2 + 60) {
                this.santa = null;
                this.nextSanta = this.time + 100 + Math.random() * 70;
            }
        }

        const deepSnow = this.pile.some(depth => depth >= 18);
        if (!this.plow && (this.buildTime >= 960 || (deepSnow && this.buildTime >= 900))) {
            this.plow = { blade: this.direction > 0 ? -12 : this.width + 12, hit: false };
        }
        if (!this.plow) return;

        const plow = this.plow;
        const previous = plow.blade;
        plow.blade += this.direction * 112 * dt;
        const left = this.column(Math.min(previous, plow.blade));
        const right = this.column(Math.max(previous, plow.blade));
        for (let i = left; i <= right; i++) this.pile[i] = 0;
        const siteX = this.site * this.width;
        if (!plow.hit && !this.relocating && (plow.blade - siteX) * this.direction >= 0) {
            plow.hit = true;
        }
        if (plow.blade < -85 || plow.blade > this.width + 85) {
            this.plow = null;
            this.direction *= -1;
            if (plow.hit) {
                this.previousSite = this.site;
                const next = this.site < 0.5 ? 0.56 : 0.18;
                this.site = next + Math.random() * 0.26;
                this.relocating = true;
                this.walkDuration = this.width * Math.abs(this.site - this.previousSite) / 38 + 1.2;
                this.buildTime = 0;
            }
        }
    }

    get santaWidth() {
        return Math.max(130, Math.min(290, this.width * 0.21));
    }

    launchSanta() {
        this.santa = { x: -this.santaWidth / 2 - 20, start: this.time };
    }

    draw(context) {
        const siteX = this.site * this.width;
        const ground = this.ground(siteX);
        const balls = !this.relocating && !this.plow?.hit && this.buildTime < 760
            ? this.snowballs(siteX)
            : [];
        if (!this.relocating && !this.plow?.hit) {
            this.drawSnowman(context, siteX, ground, balls);
        }
        this.drawPile(context);
        this.drawChildren(context, siteX, balls);
        if (this.plow) this.drawPlow(context);
        if (this.santa) this.drawSanta(context);
    }

    drawPile(context) {
        context.fillStyle = "#eef7ff";
        context.beginPath();
        context.moveTo(0, this.ground(0));
        for (let i = 0; i < this.pile.length; i++) {
            context.lineTo(Math.min(this.width, i * 8 + 4), this.height - this.pile[i]);
        }
        context.lineTo(this.width, this.ground(this.width));
        context.lineTo(this.width, this.height);
        context.lineTo(0, this.height);
        context.fill();
    }

    rollingBall(siteX, progress, trips, maxRadius, liftHeight = 0) {
        const side = siteX < this.width / 2 ? 1 : -1;
        const room = side > 0 ? this.width - siteX : siteX;
        const reach = Math.max(0, Math.min(320, this.width * 0.43, room - maxRadius - 28));
        const rollingEnd = liftHeight > 0 ? 0.9 : 1;
        const travel = Math.min(1, progress / rollingEnd);
        const leg = travel * trips * 2;
        const returning = Math.floor(leg) % 2 !== 0;
        const distance = returning ? 1 - leg % 1 : leg % 1;
        const x = siteX + side * reach * distance;
        const radius = 3 + (maxRadius - 3) * Math.pow(travel, 0.7);
        const lift = liftHeight > 0 ? Math.max(0, (progress - rollingEnd) / (1 - rollingEnd)) : 0;
        return {
            x, radius,
            y: this.ground(x) - radius - lift * liftHeight,
            direction: returning ? -side : side,
            rotation: (x - siteX) / maxRadius,
            rolling: progress < rollingEnd
        };
    }

    snowballs(siteX) {
        const middle = Math.max(0, Math.min(1, (this.buildTime - 300) / 270));
        const head = Math.max(0, Math.min(1, (this.buildTime - 570) / 190));
        return [
            this.rollingBall(siteX, Math.min(1, this.buildTime / 300), 3, 14),
            middle > 0 ? this.rollingBall(siteX, middle, 2, 10, 22) : null,
            head > 0 ? this.rollingBall(siteX, head, 2, 7.5, 39.5) : null
        ];
    }

    drawSnowman(context, x, y, balls) {
        if (!this.snowmanArtwork) return;
        const sheet = this.snowmanArtwork.snowman;
        if (this.buildTime >= 760) {
            const stage = this.buildTime >= 885 ? 2 : this.buildTime >= 810 ? 1 : 0;
            this.drawCell(context, sheet, 3, 1, stage, 0, x - 29, y - 58, 58, 58);
            return;
        }
        for (const ball of balls) {
            if (ball) this.drawSnowball(context, sheet, ball);
        }
    }

    drawSnowball(context, sheet, { x, y, radius, rotation }) {
        const cell = sheet.width / 3;
        const sample = cell * 0.39;
        context.save();
        context.translate(x, y);
        context.rotate(rotation);
        context.beginPath();
        context.arc(0, 0, radius, 0, Math.PI * 2);
        context.clip();
        context.drawImage(sheet, cell * 0.3, sheet.height * 0.61, sample, sheet.height * 0.31,
            -radius, -radius, radius * 2, radius * 2);
        context.restore();
    }

    drawChildren(context, siteX, balls) {
        if (!this.snowmanArtwork) return;
        const sheet = this.snowmanArtwork.children;
        const spacing = Math.min(1, this.width / 250);
        const celebrating = this.buildTime >= 900 && this.buildTime < 905 && !this.plow;
        const activeBall = balls[2] || balls[1] || balls[0];
        const builder = balls[1] && !balls[2] ? 1 : 0;
        for (let i = 0; i < 3; i++) {
            const phase = this.time * 6 + i * 2;
            const side = i === 0 ? -1 : 1;
            const child = this.children[i];
            const delay = i * 0.35;
            const progress = this.relocating
                ? Math.max(0, Math.min(1, (this.buildTime - delay) / (this.walkDuration - 0.8)))
                : 1;
            const location = this.relocating
                ? this.width * (this.previousSite + (this.site - this.previousSite) * progress)
                : siteX;
            let target = location + spacing * side * (23 + i * 9);
            const ball = i === builder && activeBall?.rolling ? activeBall : null;
            if (ball) target = ball.x - ball.direction * (ball.radius + 9 * spacing);

            // Work near the snowball, step away for snow, and pause before coming back.
            const chore = (this.time + i * 2.1) % (7 + i);
            const excursion = Math.max(0, Math.min(1, (chore - 2) / 1.1, (5.8 - chore) / 1.1));
            const working = !this.relocating && !celebrating && !this.plow?.hit;
            if (working && !ball) target += side * excursion * spacing * 19;
            target = Math.max(8, Math.min(this.width - 8, target));
            if (child.x === null) child.x = target;
            const maxStep = 45 * (this.frameTime || 0);
            const movement = Math.max(-maxStep, Math.min(maxStep, target - child.x));
            child.x += movement;
            const x = child.x;
            const pushing = ball && Math.abs(target - x) < 1.5;
            const walking = !celebrating && Math.abs(movement) > 0.12;
            if (walking || pushing) {
                child.stride += Math.abs(movement) / (pushing ? 1.8 : 2.8);
            }
            if (walking) {
                child.direction = Math.sign(movement);
            }
            if (pushing || celebrating) child.direction = pushing ? ball.direction : -side;
            const bounce = walking ? (1 - Math.cos(child.stride * Math.PI / 2)) * 0.45 : 0;
            const jump = celebrating ? 3 * Math.max(0, Math.sin(phase)) : 0;
            const y = this.ground(x) - bounce - jump;
            const size = i === 2 ? 30 : 35;
            context.save();
            context.translate(x, y);
            context.scale(child.direction, 1);
            if (pushing) {
                this.drawPushingChild(context, child, i, size);
            } else if (celebrating) {
                this.drawCell(context, sheet, 4, 3, 3, i, -size / 2, -size, size, size);
            } else {
                this.drawWalkingChild(context, i, walking ? Math.floor(child.stride) % 8 : 2, size);
            }
            context.restore();
        }
    }

    drawWalkingChild(context, index, frame, size) {
        const small = index === 2;
        const walk = small ? this.snowmanArtwork.greenWalk : this.snowmanArtwork.walk;
        const row = (small ? 0 : index * 2) + Math.floor(frame / 4);
        this.drawCell(context, walk, 4, small ? 2 : 4, frame % 4, row, -size / 2, -size, size, size);
    }

    drawPushingChild(context, child, index, size) {
        // Keep the reaching arms and use the walking feet below the coat.
        const split = -size * 0.29;
        context.save();
        context.beginPath();
        context.rect(-size / 2, split, size, -split);
        context.clip();
        this.drawWalkingChild(context, index, Math.floor(child.stride) % 8, size);
        context.restore();

        context.save();
        context.beginPath();
        context.rect(-size / 2, -size, size, size + split);
        context.clip();
        this.drawCell(context, this.snowmanArtwork.children, 4, 3, 2, index, -size / 2, -size, size, size);
        context.restore();
    }

    drawPlow(context) {
        const { blade } = this.plow;
        context.save();
        context.translate(blade, this.height - 2);
        context.scale(this.direction, 1);
        context.fillStyle = "#df6d2d";
        context.fillRect(-68, -21, 53, 14);
        context.fillRect(-40, -36, 22, 17);
        context.fillStyle = "#afd6e8";
        context.fillRect(-35, -33, 13, 9);
        this.oval(context, -58, -7, 7, 7, "#26313c");
        this.oval(context, -26, -7, 7, 7, "#26313c");
        this.oval(context, -31, -39, 3, 2, "#ffd367");
        this.line(context, -17, -10, -5, -8, "#566371", 4);
        this.line(context, -6, -19, 0, -1, "#f3a528", 6);
        for (let i = 0; i < 6; i++) {
            const phase = (this.time * 3 + i / 6) % 1;
            this.oval(context, 2 + phase * 25, -2 - Math.sin(Math.PI * phase) * (8 + i * 3), 2, 1.5, "#f3faff");
        }
        context.restore();
    }

    drawSanta(context) {
        if (!this.santaArtwork) return;
        const { sleigh, reindeer } = this.santaArtwork;
        const { x, start } = this.santa;
        const elapsed = this.time - start;
        const flight = elapsed * 1.8;
        const y = Math.max(55, this.height * 0.20) + Math.sin(flight) * 13;
        const scale = this.santaWidth / 340 * (1 + Math.sin(flight * 0.5) * 0.035);
        context.save();
        context.translate(x, y);
        context.rotate(Math.cos(flight) * 0.09);
        context.scale(scale, scale);
        context.translate(-170, 0);

        const stride = elapsed * 16;
        const rearRise = Math.sin(stride * Math.PI / 4) * 2.5;
        const leadRise = Math.sin((stride + 3) * Math.PI / 4) * 2.5;
        this.drawReindeer(context, reindeer, stride + 3, 235, -52 + leadRise);
        this.drawReindeer(context, reindeer, stride, 154, -45 + rearRise);

        // Continue the reins from the photographed sleigh to the moving harnesses.
        this.line(context, 132, 8, 217, 8 + rearRise, "#63432e", 1.8);
        this.line(context, 132, 8, 298, 1 + leadRise, "#63432e", 1.5);
        const sleighCrop = 980;
        const sleighWidth = 146;
        context.drawImage(sleigh, 0, 0, sleighCrop, sleigh.height,
            0, -46, sleighWidth, sleighWidth * sleigh.height / sleighCrop);
        context.restore();
    }

    drawReindeer(context, sheet, stride, x, y) {
        const frame = Math.floor(stride) % 8;
        this.drawCell(context, sheet, 4, 2, frame % 4, Math.floor(frame / 4), x, y, 105, 210 * sheet.height / sheet.width);
    }

    drawCell(context, sheet, columns, rows, column, row, x, y, width, height) {
        const left = Math.round(column * sheet.width / columns);
        const top = Math.round(row * sheet.height / rows);
        const sourceWidth = Math.round((column + 1) * sheet.width / columns) - left;
        const sourceHeight = Math.round((row + 1) * sheet.height / rows) - top;
        context.drawImage(sheet, left, top, sourceWidth, sourceHeight, x, y, width, height);
    }

    oval(context, x, y, rx, ry, color) {
        context.fillStyle = color;
        context.beginPath();
        context.ellipse(x, y, rx, ry, 0, 0, Math.PI * 2);
        context.fill();
    }

    line(context, x, y, endX, endY, color, width) {
        context.strokeStyle = color;
        context.lineWidth = width;
        context.lineCap = "round";
        context.beginPath();
        context.moveTo(x, y);
        context.lineTo(endX, endY);
        context.stroke();
    }
}
