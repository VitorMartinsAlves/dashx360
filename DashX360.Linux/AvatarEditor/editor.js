const origin = "https://360sona.com";
const screenRoot = document.querySelector("#screen");
const stage = document.querySelector("#stage");
const options = document.querySelector("#options");
const notice = document.querySelector("#notice");
const heading = document.querySelector("#heading");
const subheading = document.querySelector("#subheading");
const prompts = document.querySelector("#prompts");
const frame = document.createElement("iframe");
frame.title = "Live avatar";
frame.tabIndex = -1;
const pending = new Map();
let requestId = 0;
let resolveReady;
let rejectReady;
const ready = new Promise((resolve, reject) => { resolveReady = resolve; rejectReady = reject; });
ready.catch(() => {});
const startupTimeout = setTimeout(() => rejectReady(new Error("360sona did not connect. Check your internet connection.")), 35000);
window.addEventListener("message", ({ source, origin: messageOrigin, data }) => {
    if (source !== frame.contentWindow || messageOrigin !== origin || data?.sona !== 1) return;
    if (data.type === "ready") {
        clearTimeout(startupTimeout);
        resolveReady();
    } else if (data.type === "error") {
        clearTimeout(startupTimeout);
        rejectReady(new Error(data.error));
    } else if (data.type === "reply" && pending.has(data.rid)) {
        const { resolve, reject, timer } = pending.get(data.rid);
        clearTimeout(timer);
        pending.delete(data.rid);
        if (data.ok) resolve(data);
        else reject(new Error(data.error || "360sona could not apply that change."));
    }
});
frame.src = `${origin}/runtime.html`;
stage.append(frame);

async function runtime(type, fields = {}) {
    await ready;
    return new Promise((resolve, reject) => {
        const rid = ++requestId;
        const timer = setTimeout(() => {
            pending.delete(rid);
            reject(new Error("360sona did not finish loading."));
        }, 20000);
        pending.set(rid, { resolve, reject, timer });
        frame.contentWindow.postMessage({ ...fields, sona: 1, rid, type }, origin);
    });
}

const features = [
    ["Hair", "hair", "face", "hair"], ["Eyes", "eyes", "face", "eyes"],
    ["Eyebrows", "eyebrows", "face", "eyebrows"], ["Nose", "nose", "face"],
    ["Mouth", "mouth", "face", "mouth"], ["Chin", "chin", "face"],
    ["Ears", "ears", "face"], ["Facial Hair", "facialHair", "face", "facialHair"],
    ["Face Paint", "facialFeature", "face", "facialFeature"], ["Eye Shadow", "eyeShadow", "face", "eyeShadow"],
    ["Skin Colour", "skin", "face", "skin"], ["Body Size", "body", "full"]
];
const styles = [
    ["Tops", "shirt", "upper"], ["Trousers", "trousers", "full"], ["Shoes", "shoes", "full"],
    ["Hats", "headwear", "face"], ["Glasses", "glasses", "face"], ["Outfits", "costume", "full"],
    ["Gloves", "gloves", "upper"], ["Wristwear", "wristwear", "upper"],
    ["Rings", "ring", "upper"], ["Earrings", "earrings", "face"], ["Props", "carryable", "full"]
];
const pageSize = 12;
const photos = ["#dfead7", "#c2e4fb", "#f7d5a2", "#e3bada", "#c2d395", "#414b5e"];
let screen = configuration.manifest ? "home" : "looks";
let category, browseMode = "features", galleryPage = 0, galleryCount = 0, colourPage = 0;
let height = 0, weight = 0, look = 0, lookSeed = Date.now();
let palettes, wornColours = [];
let currentLook, beforeLooks, beforeDiscard, photo, photoBackground = 0, zoom = 2, pose = 0, busy = false, loaded = false, changed = false;
let renderId = 0, selection = 0;
const cameraPositions = ["full", "upper", "bust", "face"];
const poses = ["idle", "GenericWave", "GenericClap", "still"];

function send(action, result) {
    window.webkit.messageHandlers.avatar.postMessage(JSON.stringify({ nonce: configuration.nonce, action, result }));
}

function resize() {
    screenRoot.style.setProperty("--scale", Math.min(innerWidth / 1280, innerHeight / 720));
}
window.addEventListener("resize", resize);
resize();
document.querySelector("#credit").onclick = event => { event.preventDefault(); send("credit"); };

function button(parent, title, activate, symbol = "", pressed = false) {
    const control = document.createElement("button");
    control.type = "button";
    if (symbol) {
        const icon = document.createElement("span");
        icon.className = "symbol";
        icon.textContent = symbol;
        icon.setAttribute("aria-hidden", "true");
        control.append(icon);
    }
    const name = document.createElement("span");
    name.textContent = title;
    control.append(name);
    if (pressed) {
        control.classList.add("worn");
        control.setAttribute("aria-pressed", "true");
    }
    control.onclick = () => { if (!busy) activate(); };
    control.onpointerenter = () => {
        const index = controls().indexOf(control);
        if (index >= 0) mark(index, false);
    };
    parent.append(control);
    return control;
}

function controls() { return [...options.querySelectorAll("button:not(:disabled)")]; }
function mark(index, focus = true) {
    const list = controls();
    if (!list.length) return;
    selection = Math.min(Math.max(index, 0), list.length - 1);
    list.forEach((node, i) => node.dataset.focus = String(i === selection));
    if (focus) list[selection].focus({ preventScroll: true });
}

function move(dx, dy) {
    const list = controls();
    const selected = list[selection];
    if (!selected) return;
    const a = selected.getBoundingClientRect();
    let score = Infinity, next = selection;
    for (let i = 0; i < list.length; i++) {
        if (i === selection) continue;
        const b = list[i].getBoundingClientRect();
        const x = b.left + b.width / 2 - a.left - a.width / 2;
        const y = b.top + b.height / 2 - a.top - a.height / 2;
        const forward = dx * x + dy * y;
        const cross = Math.abs(dx * y + dy * x);
        if (forward > 4 && forward + cross * 3 < score) {
            score = forward + cross * 3;
            next = i;
        }
    }
    mark(next);
}

function showPrompts(...items) {
    const colours = { A: "#68a328", B: "#b4483f", X: "#4d83b2", Y: "#c6a12d" };
    prompts.replaceChildren(...items.map(([letter, label]) => {
        const item = document.createElement("span");
        item.className = "prompt";
        const badge = document.createElement("b");
        badge.className = "badge";
        badge.textContent = letter;
        badge.style.setProperty("--badge", colours[letter] || "#667354");
        item.append(badge, document.createTextNode(label));
        return item;
    }));
}

function updateAvatar(reply) {
    const state = reply.avatar || reply;
    if (Number.isFinite(state.height)) height = state.height;
    if (Number.isFinite(state.weight)) weight = state.weight;
    if (Array.isArray(state.colours)) wornColours = state.colours;
}

async function work(action, loading = "Applying…") {
    if (busy) return;
    busy = true;
    notice.textContent = loading;
    try {
        await action();
        if (notice.textContent === loading) notice.textContent = "";
    } catch (error) {
        notice.textContent = error.message;
    } finally {
        busy = false;
    }
}

async function shoot(shot) { if (loaded) await runtime("shot", { shot }); }

function go(next, selected = 0) {
    screen = next;
    selection = selected;
    render();
}

function render() {
    ++renderId;
    options.replaceChildren();
    subheading.textContent = "";
    screenRoot.dataset.mode = ["items", "colours", "body", "browse"].includes(screen) ? "browse" : screen;
    showPrompts(["A", "Select"], ["B", "Back"]);

    if (screen === "home") {
        heading.textContent = "Avatar Editor";
        const left = document.createElement("div"), right = document.createElement("div");
        left.className = "home-column left";
        right.className = "home-column right";
        options.append(left, right);
        button(left, "Change My Features", () => openCategories("features"), "☺");
        button(left, "Change My Style", () => openCategories("styles"), "♢");
        button(left, "Take Gamerpic", enterPhoto, "▣");
        button(right, "Choose New Avatar", chooseNewAvatar, "♟");
        button(right, "Save and Exit", save, "✓");
        button(right, "Exit Without Saving", cancel, "↪");
    } else if (screen === "looks") {
        heading.textContent = "Choose an Avatar";
        subheading.textContent = "Pick a look to make it your own";
        const left = document.createElement("div"), right = document.createElement("div");
        left.className = "looks left";
        right.className = "looks right";
        options.append(left, right);
        for (let i = 0; i < 10; i++) {
            button(i < 5 ? left : right, `Look ${i + 1}`, () => {
                if (loaded && currentLook === `${lookSeed}:${i}`) {
                    beforeLooks = null;
                    changed = true;
                    go("home");
                }
                else work(() => loadLook(i), "Loading look…");
            }, "", loaded && currentLook === `${lookSeed}:${i}`);
        }
        showPrompts(["A", "Preview / Select"], ["B", "Back"], ["X", "New Looks"]);
    } else if (screen === "browse") {
        heading.textContent = browseMode === "features" ? "Change My Features" : "Change My Style";
        const grid = shelf();
        for (const row of browseMode === "features" ? features : styles) {
            button(grid, row[0], () => pickCategory(row), browseMode === "features" ? "◉" : "♢");
        }
    } else if (screen === "items") {
        heading.textContent = category[0];
        buildItems();
    } else if (screen === "colours") {
        heading.textContent = category[1] === "skin" ? category[0] : `${category[0]} Colour`;
        buildColours();
    } else if (screen === "body") {
        heading.textContent = "Body Size";
        const grid = shelf();
        button(grid, "Shorter", () => changeShape(0, -.12));
        button(grid, "Taller", () => changeShape(0, .12));
        button(grid, "Lighter", () => changeShape(-.12, 0));
        button(grid, "Heavier", () => changeShape(.12, 0));
    } else if (screen === "photo") {
        heading.textContent = "Take Gamerpic";
        const tools = document.createElement("div");
        tools.className = "photo-tools";
        options.append(tools);
        button(tools, "Take Picture", takePicture, "▣");
        button(tools, "Change Pose", nextPose, "☺");
        button(tools, "Change Background", nextBackground, "◉");
        button(tools, "Zoom In", () => changeZoom(1), "+");
        button(tools, "Zoom Out", () => changeZoom(-1), "−");
        showPrompts(["A", "Select"], ["B", "Back"], ["X", "Pose"], ["Y", "Background"]);
    } else if (screen === "discard") {
        heading.textContent = "Avatar Editor";
        const dialog = document.createElement("div");
        dialog.className = "dialog";
        dialog.append(document.createTextNode("Leave without saving your avatar?"));
        options.append(dialog);
        button(dialog, "Keep Editing", () => go(beforeDiscard));
        button(dialog, "Discard Changes", () => send("cancel"));
    }
    mark(selection);
}

function shelf() {
    const panel = document.createElement("div");
    panel.className = "shelf";
    const grid = document.createElement("div");
    grid.className = "grid";
    panel.append(grid);
    options.append(panel);
    return grid;
}

async function loadLook(index) {
    await ready;
    const seed = `${lookSeed}-${index}`;
    const response = await fetch(`${origin}/sona/v1/avatar/random?style=plain&seed=${seed}&gender=${index % 2 ? "female" : "male"}`,
        { signal: AbortSignal.timeout(12000) });
    if (!response.ok) throw new Error(`Could not load a look (${response.status}).`);
    const data = await response.json();
    await runtime("avatar", { manifest: data.manifest });
    updateAvatar(await runtime("worn"));
    loaded = true;
    look = index;
    currentLook = `${lookSeed}:${index}`;
    changed = true;
    await shoot("full");
    render();
}

function chooseNewAvatar() {
    if (!loaded) return notice.textContent = "The avatar is still loading.";
    work(async () => {
        const { manifest } = await runtime("manifest");
        beforeLooks = { manifest, changed };
        currentLook = null;
        go("looks");
    });
}

function openCategories(mode) {
    if (!loaded) return notice.textContent = "The avatar is still loading.";
    browseMode = mode;
    go("browse");
    work(() => shoot(mode === "features" ? "face" : "full"));
}

function pickCategory(row) {
    category = row;
    galleryPage = 0;
    colourPage = 0;
    go(row[1] === "body" ? "body" : row[1] === "skin" ? "colours" : "items");
    work(() => shoot(row[2]));
}

async function buildItems() {
    const stamp = renderId;
    const grid = shelf();
    const panel = grid.parentElement;
    const label = document.createElement("p");
    label.className = "shelf-label";
    label.textContent = "Loading items…";
    panel.prepend(label);
    const slot = category[1];
    try {
        const data = await runtime("wardrobe", { section: slot, limit: pageSize, offset: galleryPage * pageSize });
        if (stamp !== renderId) return;
        galleryCount = data.total;
        label.textContent = galleryCount ? `Page ${galleryPage + 1} of ${Math.ceil(galleryCount / pageSize)}` : "No items in this category";
        const previews = [];
        for (const item of data.items) {
            const cell = button(grid, item.name, () => work(async () => {
                updateAvatar(await runtime("wear", { id: item.id, fill: true }));
                changed = true;
                grid.querySelectorAll(".worn").forEach(old => {
                    old.classList.remove("worn");
                    old.removeAttribute("aria-pressed");
                });
                cell.classList.add("worn");
                cell.setAttribute("aria-pressed", "true");
            }), "◇", item.worn);
            previews.push([cell, item.id]);
        }
        const paging = document.createElement("div");
        paging.className = "page-controls";
        panel.append(paging);
        if (galleryPage > 0) button(paging, "‹ Previous", () => changePage(-1));
        if ((galleryPage + 1) * pageSize < galleryCount) button(paging, "Next ›", () => changePage(1));
        if (category[3]) button(paging, "Colours", () => { colourPage = 0; go("colours"); });
        if (["facialHair","facialFeature","eyeShadow","headwear","glasses","gloves","wristwear","ring","earrings","carryable"].includes(slot))
            button(paging, "Remove", () => work(async () => {
                updateAvatar(await runtime("remove", { slot, fill: true }));
                changed = true;
                render();
            }));
        showPrompts(["A", "Wear"], ["B", "Back"], ...(category[3] ? [["X", "Colours"]] : []));
        mark(selection);
        for (const [cell, id] of previews) {
            if (stamp !== renderId) break;
            try {
                const response = await runtime("thumb", { id });
                if (stamp !== renderId || !response.image) break;
                const url = URL.createObjectURL(new Blob([response.image], { type: response.mime }));
                const img = document.createElement("img");
                img.alt = "";
                img.onload = img.onerror = () => URL.revokeObjectURL(url);
                img.src = url;
                cell.querySelector(".symbol")?.remove();
                cell.prepend(img);
            } catch { /* Item remains selectable by name. */ }
        }
    } catch (error) {
        if (stamp !== renderId) return;
        label.textContent = error.message;
        button(grid, "Try Again", () => render());
        mark(0);
    }
}

async function buildColours() {
    const stamp = renderId;
    const grid = shelf();
    const slot = category[3];
    try {
        palettes ??= (await runtime("colours")).slots;
        if (stamp !== renderId) return;
        const colours = palettes.find(entry => entry.slot === slot)?.swatches ?? [];
        const start = colourPage * pageSize;
        for (const [index, colour] of colours.slice(start, start + pageSize).entries()) {
            const cell = button(grid, `Colour ${start + index + 1}`, () => work(async () => {
                updateAvatar(await runtime("colour", { slot, value: start + index }));
                changed = true;
                render();
            }), "", wornColours.some(entry => entry.slot === slot && entry.hex === colour));
            const sample = document.createElement("span");
            sample.className = "symbol";
            sample.style.color = colour;
            sample.textContent = "●";
            cell.prepend(sample);
        }
        const paging = document.createElement("div");
        paging.className = "page-controls";
        grid.after(paging);
        if (colourPage > 0) button(paging, "‹ Previous", () => { colourPage--; go("colours"); });
        if (start + pageSize < colours.length) button(paging, "Next ›", () => { colourPage++; go("colours"); });
        if (!colours.length) notice.textContent = "No colours in this category.";
        mark(selection);
    } catch (error) {
        if (stamp === renderId) notice.textContent = error.message;
    }
}

function changePage(delta) {
    const next = galleryPage + delta;
    if (next < 0 || next * pageSize >= galleryCount || next === galleryPage) return;
    galleryPage = next;
    selection = 0;
    render();
}

function changeShape(dw, dh) {
    work(async () => {
        updateAvatar(await runtime("shape", {
            weight: Math.max(-1, Math.min(1, weight + dw)),
            height: Math.max(-1, Math.min(1, height + dh))
        }));
        changed = true;
    });
}

function enterPhoto() {
    if (!loaded) return notice.textContent = "The avatar is still loading.";
    go("photo");
    nextBackground(0);
    work(async () => {
        await shoot(cameraPositions[zoom]);
        await runtime("drag", { on: true });
    });
}
function changeZoom(delta) {
    zoom = Math.min(3, Math.max(0, zoom + delta));
    work(() => shoot(cameraPositions[zoom]));
}
function nextBackground(step = 1) {
    photoBackground = (photoBackground + step) % photos.length;
    stage.style.setProperty("--photo", photos[photoBackground]);
}
function nextPose() {
    pose = (pose + 1) % poses.length;
    work(() => runtime("play", { clip: poses[pose] }));
}
function takePicture() {
    work(async () => {
        photo = await capture(256, photos[photoBackground]);
        changed = true;
        notice.textContent = "Gamerpic taken. Select Save and Exit to use it.";
        go("home", 4);
        await runtime("drag", { on: false });
        await shoot("full");
    }, "Taking picture…");
}

async function capture(height, background) {
    const { png } = await runtime("snapshot");
    if (!png) throw new Error("360sona did not return a picture.");
    const image = new Image();
    image.src = png;
    await image.decode();
    const canvas = document.createElement("canvas");
    canvas.height = height;
    canvas.width = background ? height : Math.round(height * image.naturalWidth / image.naturalHeight);
    const ctx = canvas.getContext("2d");
    if (background) {
        ctx.fillStyle = background;
        ctx.fillRect(0, 0, height, height);
    }
    const scale = Math.max(canvas.width / image.naturalWidth, canvas.height / image.naturalHeight);
    const w = image.naturalWidth * scale, h = image.naturalHeight * scale;
    ctx.drawImage(image, (canvas.width - w) / 2, (canvas.height - h) / 2, w, h);
    return canvas.toDataURL("image/png");
}

function save() {
    if (!loaded) return notice.textContent = "The avatar is still loading.";
    work(async () => {
        const { manifest } = await runtime("manifest");
        if (typeof manifest !== "string" || manifest.length !== 1336) throw new Error("Invalid avatar manifest.");
        let portrait = null;
        try {
            await shoot("full");
            await runtime("play", { clip: "idle" });
            portrait = await capture(320);
        } catch { /* A manifest is still usable without a dashboard snapshot. */ }
        send("save", { Manifest: manifest, Portrait: portrait, Gamerpic: photo });
    }, "Saving avatar…");
}

function cancel() {
    if (changed) {
        beforeDiscard = screen;
        go("discard");
    }
    else send("cancel");
}
function back() {
    if (screen === "discard") return go(beforeDiscard);
    if (screen === "colours" && category[1] !== "skin") return go("items");
    if (["items", "colours", "body"].includes(screen)) return go("browse");
    if (screen === "looks") {
        if (!beforeLooks) return cancel();
        return work(async () => {
            await runtime("avatar", { manifest: beforeLooks.manifest });
            updateAvatar(await runtime("worn"));
            changed = beforeLooks.changed;
            beforeLooks = null;
            go("home", 3);
        }, "Restoring your avatar…");
    }
    if (screen === "home") return cancel();
    const wasPhoto = screen === "photo";
    go("home");
    work(async () => {
        if (wasPhoto && loaded) await runtime("drag", { on: false });
        await shoot("full");
    });
}

window.avatarPad = function (action) {
    if (busy) {
        if (action === "Back" && !loaded) send("cancel");
        return;
    }
    const directions = { Left: [-1, 0], Right: [1, 0], Up: [0, -1], Down: [0, 1] };
    if (action in directions) return move(...directions[action]);
    if (action === "Accept") controls()[selection]?.click();
    if (action === "Back") back();
    if (action === "Details") {
        if (screen === "photo") nextPose();
        if (screen === "looks") {
            lookSeed++;
            work(() => loadLook(look), "Loading look…");
        }
        if (screen === "items" && category[3]) { colourPage = 0; go("colours"); }
    }
    if (action === "Search" && screen === "photo") nextBackground();
    const backwards = action === "PreviousTab" || action === "LeftTrigger";
    if (backwards || action === "NextTab" || action === "RightTrigger") {
        if (screen === "items") changePage(backwards ? -1 : 1);
        if (screen === "photo") changeZoom(backwards ? -1 : 1);
    }
};

window.addEventListener("keydown", event => {
    const action = {
        ArrowUp: "Up", ArrowDown: "Down", ArrowLeft: "Left", ArrowRight: "Right",
        Enter: "Accept", " ": "Accept", Escape: "Back", Backspace: "Back",
        x: "Details", y: "Search", PageUp: "PreviousTab", PageDown: "NextTab"
    }[event.key];
    if (action) {
        event.preventDefault();
        window.avatarPad(action);
    }
});

render();
work(async () => {
    if (configuration.manifest) {
        await runtime("avatar", { manifest: configuration.manifest });
        updateAvatar(await runtime("worn"));
        loaded = true;
        await shoot("full");
    } else {
        await loadLook(0);
        changed = false;
    }
}, "Connecting to 360sona…");
