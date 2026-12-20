let active = null;

const keyMap = new Map([
    ["w", "w"], ["arrowup", "w"], ["s", "s"], ["arrowdown", "s"],
    ["a", "a"], ["arrowleft", "a"], ["d", "d"], ["arrowright", "d"]
]);

export function start(surface, dotnet, frameObserver = null) {
    if (!surface || typeof dotnet?.invokeMethodAsync !== "function"
        || (frameObserver !== null && typeof frameObserver !== "function"))
        throw new TypeError("A look surface and .NET callback reference are required.");

    stop();

    const keyboardHeld = new Set();
    const pointerHeld = new Map();
    let lastFrame = 0;
    let frameCallbackPending = false;
    let lastForward = 0;
    let lastStrafe = 0;
    let source = "keyboard";
    let touchLook = null;

    const state = { surface, frame: 0, handlers: null };
    active = state;

    const isHeld = key => keyboardHeld.has(key) || [...pointerHeld.values()].includes(key);
    const axes = () => ({
        forward: Number(isHeld("w")) - Number(isHeld("s")),
        strafe: Number(isHeld("d")) - Number(isHeld("a"))
    });
    const invoke = (method, ...args) => {
        if (active !== state) return;
        void dotnet.invokeMethodAsync(method, ...args).catch(error => {
            console.error("ConstructorBots semantic callback failed; stopping input adapter.", method, error);
            if (active === state) stop();
        });
    };
    const publishMove = (reason = source) => {
        const value = axes();
        if (value.forward === lastForward && value.strafe === lastStrafe) return;
        lastForward = value.forward;
        lastStrafe = value.strafe;
        invoke("OnMove", value.forward, value.strafe, reason);
    };
    const navButton = target => target instanceof Element ? target.closest("[data-nav-key]") : null;
    const isEditableTarget = target => target instanceof Element
        && target.closest('input, textarea, select, [contenteditable=""], [contenteditable="true"], [role="textbox"]') !== null;
    const keydown = event => {
        // Navigation keys must not hijack text entry in host-owned forms or chat fields.
        if (isEditableTarget(event.target)) return;
        const key = keyMap.get(event.key.toLowerCase());
        if (!key) return;
        event.preventDefault();
        source = "keyboard";
        keyboardHeld.add(key);
        publishMove();
    };
    const keyup = event => {
        const key = keyMap.get(event.key.toLowerCase());
        if (!key || !keyboardHeld.has(key)) return;
        event.preventDefault();
        source = "keyboard";
        keyboardHeld.delete(key);
        publishMove();
    };
    const releaseAll = reason => {
        keyboardHeld.clear();
        pointerHeld.clear();
        touchLook = null;
        source = reason;
        publishMove(reason);
    };
    const blur = () => releaseAll("browser-focus-loss");
    const visibility = () => {
        if (document.visibilityState !== "visible") releaseAll("document-hidden");
    };
    const click = event => {
        if (event.pointerType === "touch" || window.matchMedia("(pointer: coarse)").matches) return;
        if (document.pointerLockElement === surface || !surface.requestPointerLock) return;
        try {
            const request = surface.requestPointerLock();
            if (request && typeof request.catch === "function") void request.catch(() => {});
        } catch {
            // Pointer lock is optional; the probe remains usable without it.
        }
    };
    const mousemove = event => {
        if (document.pointerLockElement !== surface) return;
        const yaw = Math.max(-360, Math.min(360, event.movementX * 0.12));
        const pitch = Math.max(-180, Math.min(180, -event.movementY * 0.12));
        if (yaw !== 0 || pitch !== 0) invoke("OnLook", yaw, pitch, "pointer");
    };
    const pointerdown = event => {
        const button = navButton(event.target);
        if (button) {
            event.preventDefault();
            source = "touch";
            try { button.setPointerCapture?.(event.pointerId); }
            catch { /* Pointer capture is optional for synthetic/unsupported pointer sources. */ }
            pointerHeld.set(event.pointerId, button.dataset.navKey);
            publishMove("touch");
            return;
        }
        if (event.pointerType === "touch" && event.target instanceof Element
            && event.target.closest("[data-look-surface]")) {
            event.preventDefault();
            touchLook = { id: event.pointerId, x: event.clientX, y: event.clientY };
            try { surface.setPointerCapture?.(event.pointerId); }
            catch { /* Pointer capture is optional for synthetic/unsupported pointer sources. */ }
        }
    };
    const pointermove = event => {
        if (!touchLook || event.pointerId !== touchLook.id) return;
        const dx = event.clientX - touchLook.x;
        const dy = event.clientY - touchLook.y;
        touchLook.x = event.clientX;
        touchLook.y = event.clientY;
        if (dx !== 0 || dy !== 0) invoke("OnLook", dx * 0.35, -dy * 0.35, "touch");
    };
    const releasePointer = event => {
        if (!pointerHeld.has(event.pointerId)) return;
        pointerHeld.delete(event.pointerId);
        source = "touch";
        publishMove("touch");
    };
    const pointerup = event => {
        if (touchLook && event.pointerId === touchLook.id) {
            touchLook = null;
            return;
        }
        releasePointer(event);
    };
    const pointercancel = event => {
        if (touchLook && event.pointerId === touchLook.id) touchLook = null;
        releasePointer(event);
    };
    const lostpointercapture = event => {
        if (touchLook && event.pointerId === touchLook.id) touchLook = null;
        releasePointer(event);
    };
    const tick = timestamp => {
        if (active !== state) return;
        const elapsed = lastFrame === 0 ? 0 : Math.min(0.25, (timestamp - lastFrame) / 1000);
        lastFrame = timestamp;
        // Do not enqueue an unbounded stream of .NET interop calls when a host
        // frame takes longer than one browser animation interval. Input callbacks
        // remain event-driven; frame advancement is serialized and may skip a
        // presentation interval rather than building latency in the interop queue.
        if (!frameCallbackPending) {
            frameCallbackPending = true;
            void dotnet.invokeMethodAsync("OnFrame", elapsed)
                .then(snapshot => {
                    if (active === state && typeof frameObserver === "function")
                        return frameObserver(snapshot);
                    return undefined;
                })
                .catch(error => {
                    console.error("ConstructorBots OnFrame callback failed; stopping input adapter.", error);
                    if (active === state) stop();
                })
                .finally(() => { frameCallbackPending = false; });
        }
        state.frame = requestAnimationFrame(tick);
    };

    state.handlers = {
        keydown, keyup, blur, visibility, click, mousemove,
        pointerdown, pointermove, pointerup, pointercancel, lostpointercapture
    };
    window.addEventListener("keydown", keydown, { passive: false });
    window.addEventListener("keyup", keyup, { passive: false });
    window.addEventListener("blur", blur);
    document.addEventListener("visibilitychange", visibility);
    surface.addEventListener("click", click);
    document.addEventListener("mousemove", mousemove);
    document.addEventListener("pointerdown", pointerdown, { passive: false });
    document.addEventListener("pointermove", pointermove, { passive: false });
    document.addEventListener("pointerup", pointerup, { passive: false });
    document.addEventListener("pointercancel", pointercancel, { passive: false });
    document.addEventListener("lostpointercapture", lostpointercapture);
    state.frame = requestAnimationFrame(tick);
}

export function stop() {
    const state = active;
    if (!state) return;
    active = null;

    const { surface, frame, handlers } = state;
    cancelAnimationFrame(frame);
    window.removeEventListener("keydown", handlers.keydown);
    window.removeEventListener("keyup", handlers.keyup);
    window.removeEventListener("blur", handlers.blur);
    document.removeEventListener("visibilitychange", handlers.visibility);
    surface.removeEventListener("click", handlers.click);
    document.removeEventListener("mousemove", handlers.mousemove);
    document.removeEventListener("pointerdown", handlers.pointerdown);
    document.removeEventListener("pointermove", handlers.pointermove);
    document.removeEventListener("pointerup", handlers.pointerup);
    document.removeEventListener("pointercancel", handlers.pointercancel);
    document.removeEventListener("lostpointercapture", handlers.lostpointercapture);
    if (document.pointerLockElement === surface) document.exitPointerLock?.();
}
