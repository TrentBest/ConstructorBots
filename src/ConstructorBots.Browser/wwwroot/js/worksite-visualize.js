import { start as startInput, stop as stopInput } from "./first-person-input.js";
import { parseVisualizerBrowserSubmission } from "../visualize/browser-submission.mjs";
import { createVisualizerWebGpuBackend } from "../visualize/browser-webgpu-backend.mjs";

let active = null;

export async function start(canvas, submissionJson, dotnet) {
    stop();
    if (!canvas || typeof dotnet?.invokeMethodAsync !== "function")
        throw new TypeError("A worksite canvas and .NET player-session callback are required.");
    if (!navigator.gpu)
        throw new Error("WebGPU is unavailable. Open this experience in a WebGPU-capable browser.");

    const adapter = await navigator.gpu.requestAdapter();
    if (!adapter) throw new Error("The browser did not provide a WebGPU adapter.");
    const device = await adapter.requestDevice();
    const context = canvas.getContext("webgpu");
    if (!context) {
        device.destroy();
        throw new Error("The worksite canvas could not create a WebGPU context.");
    }

    const format = navigator.gpu.getPreferredCanvasFormat();
    const resize = () => {
        const ratio = Math.max(1, Math.min(2, window.devicePixelRatio || 1));
        const width = Math.max(1, Math.round(canvas.clientWidth * ratio));
        const height = Math.max(1, Math.round(canvas.clientHeight * ratio));
        if (canvas.width === width && canvas.height === height) return;
        canvas.width = width;
        canvas.height = height;
        context.configure({ device, format, alphaMode: "opaque" });
    };
    resize();

    const backend = createVisualizerWebGpuBackend({ device, context, format });
    const state = {
        canvas,
        device,
        context,
        backend,
        source: JSON.parse(submissionJson),
        latestPose: null,
        resizeObserver: null,
        disposed: false
    };
    active = state;

    const renderPose = pose => {
        if (active !== state || state.disposed) return;
        resize();
        state.latestPose = pose;
        const position = [pose.x, 1.65, pose.z];
        const submission = parseVisualizerBrowserSubmission({
            ...state.source,
            view: {
                ...state.source.view,
                observerPosition: position,
                viewMatrix: createViewMatrix(position, pose.yawDegrees, pose.pitchDegrees),
                projectionMatrix: createProjectionMatrix(canvas.width / canvas.height)
            }
        });
        const result = backend.render(submission);
        canvas.dataset.ready = "true";
        canvas.dataset.drawCalls = String(result.drawCalls);
        canvas.dataset.indexCount = String(result.indexCount);
        canvas.dataset.sourceRevision = String(result.sourceRevision);
        canvas.dataset.observerX = Number(pose.x).toFixed(3);
        canvas.dataset.observerZ = Number(pose.z).toFixed(3);
        canvas.dataset.yaw = Number(pose.yawDegrees).toFixed(3);
        canvas.dataset.renderStatus = "SUBMITTED";
        const status = canvas.parentElement?.querySelector("[data-testid='worksite-render-status']");
        if (status) status.textContent = "WEBGPU / " + result.drawCalls + " DRAWS / SOURCE REV " + result.sourceRevision;
    };

    state.resizeObserver = new ResizeObserver(resize);
    state.resizeObserver.observe(canvas);
    startInput(canvas, dotnet, renderPose);
    canvas.dataset.host = "constructorbots-worksite";
    return true;
}

export function updateSubmission(submissionJson) {
    if (!active || active.disposed) return;
    active.source = JSON.parse(submissionJson);
    if (active.latestPose) {
        const position = [active.latestPose.x, 1.65, active.latestPose.z];
        const submission = parseVisualizerBrowserSubmission({
            ...active.source,
            view: {
                ...active.source.view,
                observerPosition: position,
                viewMatrix: createViewMatrix(position, active.latestPose.yawDegrees, active.latestPose.pitchDegrees),
                projectionMatrix: createProjectionMatrix(active.canvas.width / active.canvas.height)
            }
        });
        const result = active.backend.render(submission);
        active.canvas.dataset.sourceRevision = String(result.sourceRevision);
        active.canvas.dataset.drawCalls = String(result.drawCalls);
        active.canvas.dataset.indexCount = String(result.indexCount);
        const status = active.canvas.parentElement?.querySelector("[data-testid='worksite-render-status']");
        if (status) status.textContent = "WEBGPU / " + result.drawCalls + " DRAWS / SOURCE REV " + result.sourceRevision;
    }
}

export function stop() {
    const state = active;
    if (!state) return;
    active = null;
    state.disposed = true;
    stopInput();
    state.resizeObserver?.disconnect();
    state.backend.dispose();
    try { state.context.unconfigure(); } catch { /* Context teardown is best-effort. */ }
    state.device.destroy();
}

function createViewMatrix(position, yawDegrees, pitchDegrees) {
    const yaw = yawDegrees * Math.PI / 180;
    const pitch = pitchDegrees * Math.PI / 180;
    const forward = normalize([
        Math.sin(yaw) * Math.cos(pitch),
        Math.sin(pitch),
        -Math.cos(yaw) * Math.cos(pitch)
    ]);
    const zAxis = normalize([-forward[0], -forward[1], -forward[2]]);
    const xAxis = normalize(cross([0, 1, 0], zAxis));
    const yAxis = cross(zAxis, xAxis);
    const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
    return [
        xAxis[0], yAxis[0], zAxis[0], 0,
        xAxis[1], yAxis[1], zAxis[1], 0,
        xAxis[2], yAxis[2], zAxis[2], 0,
        -dot(xAxis, position), -dot(yAxis, position), -dot(zAxis, position), 1
    ];
}

function cross(a, b) {
    return [
        a[1] * b[2] - a[2] * b[1],
        a[2] * b[0] - a[0] * b[2],
        a[0] * b[1] - a[1] * b[0]
    ];
}

function normalize(value) {
    const length = Math.hypot(value[0], value[1], value[2]);
    if (length < 1e-8) throw new Error("The observer view basis became degenerate.");
    return [value[0] / length, value[1] / length, value[2] / length];
}

function createProjectionMatrix(aspectRatio) {
    const near = 0.1;
    const far = 400;
    const yScale = 1 / Math.tan(65 * Math.PI / 360);
    const xScale = yScale / Math.max(0.1, aspectRatio);
    const depth = far / (near - far);
    return [
        xScale, 0, 0, 0,
        0, yScale, 0, 0,
        0, 0, depth, -1,
        0, 0, near * depth, 0
    ];
}


const CONSTRUX_DATABASE = "constructorbots-construx-designs";
const CONSTRUX_STORE = "designs";

function openConstruxDatabase() {
    return new Promise((resolve, reject) => {
        const request = indexedDB.open(CONSTRUX_DATABASE, 1);
        request.onupgradeneeded = () => {
            const database = request.result;
            if (!database.objectStoreNames.contains(CONSTRUX_STORE))
                database.createObjectStore(CONSTRUX_STORE, { keyPath: "designId" });
        };
        request.onsuccess = () => resolve(request.result);
        request.onerror = () => reject(request.error || new Error("Construx design database could not be opened."));
    });
}

export async function saveConstruxDesign(designJson) {
    const design = JSON.parse(designJson);
    if (!design || typeof design.designId !== "string" || !design.designId.trim())
        throw new TypeError("A stable Construx design ID is required for browser-local persistence.");
    const database = await openConstruxDatabase();
    try {
        await new Promise((resolve, reject) => {
            const transaction = database.transaction(CONSTRUX_STORE, "readwrite");
            transaction.objectStore(CONSTRUX_STORE).put({
                designId: design.designId,
                json: designJson,
                savedAt: new Date().toISOString()
            });
            transaction.oncomplete = () => resolve();
            transaction.onerror = () => reject(transaction.error || new Error("Construx design save failed."));
            transaction.onabort = () => reject(transaction.error || new Error("Construx design save was aborted."));
        });
        return true;
    } finally {
        database.close();
    }
}

export async function loadConstruxDesign(designId) {
    const database = await openConstruxDatabase();
    try {
        return await new Promise((resolve, reject) => {
            const transaction = database.transaction(CONSTRUX_STORE, "readonly");
            const request = transaction.objectStore(CONSTRUX_STORE).get(designId);
            request.onsuccess = () => resolve(request.result?.json ?? null);
            request.onerror = () => reject(request.error || new Error("Construx design could not be resumed."));
        });
    } finally {
        database.close();
    }
}
