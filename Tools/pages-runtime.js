// The origin is public. This is a redistribution deterrent, not a private key store.
function viewerAllowed(home) {
    if (location.origin !== home.origin || ![home.pathname, home.pathname + "index.html"].includes(location.pathname))
        return false;
    try {
        return window.top.location.origin === home.origin;
    } catch {
        return false;
    }
}

function configureViewer(config, container, mobileUrl) {
    const mobile = /iPhone|iPad|iPod|Android/i.test(navigator.userAgent) ||
        (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);
    if (mobile) {
        const meta = document.createElement("meta");
        meta.name = "viewport";
        meta.content = "width=device-width, initial-scale=1, user-scalable=no";
        document.head.appendChild(meta);
        container.className = "unity-mobile";
        document.querySelector("#viewer-camera-guide").textContent = "单指横滑空白处转动角色，双指同向滑动环绕，捏合缩放。双击空白处复位。";
        bindTouch(container.querySelector("canvas"));
        config.dataUrl = mobileUrl;
        // Budget the backing buffer, leaving CSS layout and touch coordinates to Unity.
        const low = navigator.deviceMemory <= 4 || navigator.hardwareConcurrency <= 4;
        const area = Math.max(1, screen.width * screen.height);
        config.devicePixelRatio = Math.min(devicePixelRatio, low ? 1.25 : 1.7,
            Math.sqrt((low ? 600000 : 1000000) / area));
    }
    return mobile;
}

function viewerCacheName() {
    return "lcl-viewer-mobile-v1:" + location.pathname.replace(/index[.]html$/, "");
}

async function openViewerCache() {
    try { return window.caches ? await caches.open(viewerCacheName()) : null; }
    catch { return null; }
}

async function cleanViewerCache(cache, keep) {
    if (!cache) return;
    try {
        const urls = new Set(keep.map(url => new URL(url, location.href).href));
        for (const entry of await cache.keys())
            if (!urls.has(entry.url)) await cache.delete(entry);
    } catch { /* Storage may be disabled or full. */ }
}

// Cache immutable release files. If a stored response fails to decode, retry
// once from the network; storage errors must never prevent the viewer opening.
async function readViewerAsset(cachePromise, url, decode) {
    const cache = await cachePromise;
    let hit;
    if (cache) {
        try { hit = await cache.match(url); } catch { /* Read from the network. */ }
        if (hit) {
            try { return await decode(hit); }
            catch {
                try { await cache.delete(url); } catch { /* Best effort. */ }
            }
        }
    }
    const response = await fetch(url, {cache: hit ? "reload" : "force-cache"});
    if (!response.ok) throw new Error("HTTP " + response.status + " " + url);
    let writing;
    if (cache) {
        try { writing = cache.put(url, response.clone()).catch(() => {}); }
        catch { /* Continue if cloning or storing the response is unsupported. */ }
    }
    try { return await decode(response); }
    catch (error) {
        if (cache) {
            await writing;
            try { await cache.delete(url); } catch { /* Best effort. */ }
        }
        throw error;
    }
}

async function unpackViewer(response, wasmName, size, onProgress) {
    if (!window.crypto?.subtle || typeof DecompressionStream === "undefined")
        throw new Error("请使用支持安全解码的新版浏览器。");

    // Fetch exposes HTTP-decoded bytes. Pages may gzip the sealed bundle a
    // second time, so only its original release length is safe to allocate.
    let bytes;
    if (response.body) {
        bytes = new Uint8Array(size);
        let received = 0;
        const reader = response.body.getReader();
        try {
            for (;;) {
                const {value, done} = await reader.read();
                if (done) break;
                if (received + value.length > size) throw new Error("Invalid asset length");
                bytes.set(value, received);
                received += value.length;
                onProgress(received / size);
            }
        } finally { reader.releaseLock(); }
        if (received !== size) throw new Error("Incomplete asset download");
    } else {
        bytes = new Uint8Array(await response.arrayBuffer());
        if (bytes.length !== size) throw new Error("Incomplete asset download");
        onProgress(1);
    }
    const base = new URL("./", location.href).href;
    const context = new TextEncoder().encode(base + "|" + wasmName);
    const digest = await crypto.subtle.digest("SHA-256", context);
    const key = await crypto.subtle.importKey("raw", digest, "AES-GCM", false, ["decrypt"]);
    const compressed = await crypto.subtle.decrypt({
        name: "AES-GCM", iv: bytes.subarray(0, 12), additionalData: context
    }, key, bytes.subarray(12));
    const stream = new Blob([compressed]).stream().pipeThrough(new DecompressionStream("gzip"));
    const data = restoreViewerData(new Uint8Array(await new Response(stream).arrayBuffer()));
    if (new TextDecoder().decode(data.subarray(0, 15)) !== "UnityWebData1.0")
        throw new Error("资源格式错误，请刷新重试。");
    return data;
}

// Unity's camera reads Mouse.current. Translate only canvas touches, so HTML
// controls retain native taps and a touch never fires both UI input paths.
function bindTouch(canvas) {
    canvas.style.touchAction = "none";
    let finger = null, pair = null, pointerType = null;
    // The Unity camera consumes Mouse.current. Keep the physical device type
    // for UI controls when this adapter turns a finger into mouse input.
    function rememberSource(event) {
        pointerType = event.pointerType;
        canvas.viewerTouchMouse = pointerType === "touch";
    }
    canvas.addEventListener("pointerdown", rememberSource, true);
    canvas.addEventListener("pointermove", rememberSource, true);
    function mouse(type, point, buttons, button = 0) {
        canvas.dispatchEvent(new MouseEvent(type, {
            bubbles: true, cancelable: true, view: window, buttons, button,
            clientX: point.clientX, clientY: point.clientY
        }));
    }
    function release() {
        if (finger) mouse("mouseup", finger, 0);
        if (pair?.mode === "orbit") mouse("mouseup", pair.point, 0, 2);
        finger = pair = pointerType = null;
    }
    function twoFingers(a, b) {
        const point = {clientX: (a.clientX + b.clientX) / 2, clientY: (a.clientY + b.clientY) / 2};
        const distance = Math.hypot(a.clientX - b.clientX, a.clientY - b.clientY);
        if (!pair) {
            release();
            canvas.dispatchEvent(new Event("viewer-multitouch"));
            pair = {point, distance, mode: null};
            return;
        }
        const spread = distance - pair.distance;
        if (!pair.mode) {
            const travel = Math.hypot(point.clientX - pair.point.clientX, point.clientY - pair.point.clientY);
            if (Math.max(travel, Math.abs(spread)) < 8) return;
            // Lock the gesture until release so imperfect pinches never orbit.
            pair.mode = Math.abs(spread) >= travel ? "zoom" : "orbit";
            if (pair.mode === "orbit") {
                mouse("mousemove", pair.point, 0);
                mouse("mousedown", pair.point, 2, 2);
            }
        }
        pair.point = point;
        if (pair.mode === "orbit") {
            mouse("mousemove", point, 2, 2);
        } else if (Math.abs(spread) >= 36) {
            mouse("mousemove", point, 0);
            canvas.dispatchEvent(new WheelEvent("wheel", {
                bubbles: true, cancelable: true, view: window, ...point,
                deltaY: spread > 0 ? -100 : 100
            }));
            pair.distance = distance;
        }
    }
    function handle(event) {
        if (event.cancelable) event.preventDefault();
        event.stopImmediatePropagation();
        const points = event.targetTouches;
        if (event.type === "touchcancel" || !points.length) {
            if (event.type === "touchend" && finger && event.changedTouches.length)
                finger = event.changedTouches[0];
            release();
        } else if (points.length >= 2) {
            twoFingers(points[0], points[1]);
        } else if (pair) {
            // Lifting one finger ends the gesture without starting a new grab.
            release();
        } else if (event.type === "touchstart") {
            canvas.viewerTouchMouse = pointerType !== "pen" && points[0].touchType !== "stylus";
            finger = points[0];
            mouse("mousemove", finger, 0);
            mouse("mousedown", finger, 1);
        } else if (finger && event.type === "touchmove") {
            finger = points[0];
            mouse("mousemove", finger, 1);
        }
    }
    for (const type of ["touchstart", "touchmove", "touchend", "touchcancel"])
        canvas.addEventListener(type, handle, { capture: true, passive: false });
    window.addEventListener("blur", release);
}

async function compileViewer(response) {
    const mime = (response.headers.get("Content-Type") || "").split(";")[0].trim().toLowerCase();
    if (typeof WebAssembly.compileStreaming === "function" && mime === "application/wasm")
        return WebAssembly.compileStreaming(response);
    return WebAssembly.compile(await response.arrayBuffer());
}

function loadViewerScript(url) {
    return new Promise((resolve, reject) => {
        const script = document.createElement("script");
        script.onload = () => { script.remove(); resolve(); };
        script.onerror = () => {
            script.remove();
            reject(new Error("无法加载运行脚本，请刷新重试。"));
        };
        script.src = url;
        document.body.appendChild(script);
    });
}

async function loadViewerFramework(response) {
    const blob = new Blob([await response.arrayBuffer()], {type: "application/javascript"});
    const url = URL.createObjectURL(blob);
    try {
        await loadViewerScript(url);
        if (typeof window.unityFramework !== "function") throw new Error("运行脚本无效，请刷新重试。");
        const framework = window.unityFramework;
        window.unityFramework = null;
        return framework;
    } finally { URL.revokeObjectURL(url); }
}

async function startViewer(canvas, config, loaderUrl, sizes) {
    const cache = openViewerCache();
    const keep = [...Object.keys(sizes), config.frameworkUrl, config.codeUrl];
    const progress = p => brandLoading.progress(.60 * p);
    let [data, module, framework] = await Promise.all([
        readViewerAsset(cache, config.dataUrl, r => unpackViewer(r, config.codeUrl, sizes[config.dataUrl], progress)),
        readViewerAsset(cache, config.codeUrl, compileViewer),
        readViewerAsset(cache, config.frameworkUrl, loadViewerFramework),
        loadViewerScript(loaderUrl)
    ]);
    brandLoading.progress(.70);
    config.takeViewerData = () => { const bytes = data; data = null; return bytes; };
    config.takeViewerFramework = () => framework;
    config.instantiateWasm = function(imports, receive) {
        WebAssembly.instantiate(module, imports)
            .then(instance => receive(instance, module))
            .catch(error => this.startupErrorHandler(error));
        return {};
    };
    const instance = await createUnityInstance(canvas, config, p => brandLoading.progress(.70 + .30 * p));
    cleanViewerCache(await cache, keep);
    return instance;
}
