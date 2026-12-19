let active = null;
const keyMap = new Map([
    ["w", "w"], ["arrowup", "w"], ["s", "s"], ["arrowdown", "s"],
    ["a", "a"], ["arrowleft", "a"], ["d", "d"], ["arrowright", "d"]
]);

export function start(surface, dotnet) {
    stop();
    const held = new Set();
    let frame = 0;
    let lastFrame = 0;
    let lastForward = 0;
    let lastStrafe = 0;
    let source = "keyboard";

    const axes = () => ({
        forward: Number(held.has("w")) - Number(held.has("s")),
        strafe: Number(held.has("d")) - Number(held.has("a"))
    });
    const invoke = (method, ...args) => {
        if (!active) return;
        void dotnet.invokeMethodAsync(method, ...args).catch(() => stop());
    };
    const navButton = target => target instanceof Element ? target.closest("[data-nav-key]") : null;
    const publishMove = (reason = source) => {
        const value = axes();
        if (value.forward === lastForward && value.strafe === lastStrafe) return;
        lastForward = value.forward;
        lastStrafe = value.strafe;
        invoke("OnMove", value.forward, value.strafe, reason);
    };
    const keydown = event => {
        const key = keyMap.get(event.key.toLowerCase());
        if (!key) return;
        event.preventDefault();
        source = "keyboard";
        held.add(key);
        publishMove();
    };
    const keyup = event => {
        const key = keyMap.get(event.key.toLowerCase());
        if (!key) return;
        event.preventDefault();
        source = "keyboard";
        held.delete(key);
        publishMove();
    };
    const releaseAll = reason => {
        held.clear();
        source = reason;
        publishMove(reason);
    };
    const blur = () => releaseAll("browser-focus-loss");
    const visibility = () => {
        if (document.visibilityState !== "visible") releaseAll("document-hidden");
    };
    const click = () => {
        if (document.pointerLockElement !== surface && surface.requestPointerLock)
            void surface.requestPointerLock();
    };
    const mousemove = event => {
        if (document.pointerLockElement !== surface) return;
        const yaw = Math.max(-360, Math.min(360, event.movementX * 0.12));
        const pitch = Math.max(-180, Math.min(180, -event.movementY * 0.12));
        if (yaw !== 0 || pitch !== 0)
            invoke("OnLook", yaw, pitch, "pointer");
    };
    const pointerdown = event => {
        const button = navButton(event.target);
        if (!button) return;
        event.preventDefault();
        source = "touch";
        button.setPointerCapture?.(event.pointerId);
        held.add(button.dataset.navKey);
        publishMove("touch");
    };
    const pointerup = event => {
        const button = event.target.closest("[data-nav-key]");
        if (!button) return;
        event.preventDefault();
        held.delete(button.dataset.navKey);
        publishMove("touch");
    };
    const tick = timestamp => {
        if (!active) return;
        const elapsed = lastFrame === 0 ? 0 : Math.min(0.25, (timestamp - lastFrame) / 1000);
        lastFrame = timestamp;
        void dotnet.invokeMethodAsync("OnFrame", elapsed);
        frame = requestAnimationFrame(tick);
    };

    active = { surface, frame, handlers: { keydown, keyup, blur, visibility, click, mousemove, pointerdown, pointerup } };
    window.addEventListener("keydown", keydown, { passive: false });
    window.addEventListener("keyup", keyup, { passive: false });
    window.addEventListener("blur", blur);
    document.addEventListener("visibilitychange", visibility);
    surface.addEventListener("click", click);
    document.addEventListener("mousemove", mousemove);
    document.addEventListener("pointerdown", pointerdown, { passive: false });
    document.addEventListener("pointerup", pointerup, { passive: false });
    document.addEventListener("pointercancel", pointercancel, { passive: false });
    document.addEventListener("lostpointercapture", lostpointercapture);
    state.frame = requestAnimationFrame(tick);
}

export function stop() {
    if (!active) return;
    const { surface, frame, handlers } = active;
    cancelAnimationFrame(frame);
    window.removeEventListener("keydown", handlers.keydown);
    window.removeEventListener("keyup", handlers.keyup);
    window.removeEventListener("blur", handlers.blur);
    document.removeEventListener("visibilitychange", handlers.visibility);
    surface.removeEventListener("click", handlers.click);
    document.removeEventListener("mousemove", handlers.mousemove);
    document.removeEventListener("pointerdown", handlers.pointerdown);
    document.removeEventListener("pointerup", handlers.pointerup);
    document.removeEventListener("pointercancel", handlers.pointercancel);
    document.removeEventListener("lostpointercapture", handlers.lostpointercapture);
    if (document.pointerLockElement === surface) document.exitPointerLock?.();
    active = null;
}
