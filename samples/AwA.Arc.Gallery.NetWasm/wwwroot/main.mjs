const VALID_BUNDLES = new Set(['core', 'ai', 'blocks', 'editor', 'markdown', 'studio', 'office']);
const BUNDLE_LABELS = {
    core: 'Core & Pro',
    ai: 'AI & Special',
    blocks: 'Blocks & Charts',
    editor: 'Code Editor · Diff · Formula',
    markdown: 'Markdown · Chat · RichText · A2UI',
    studio: 'Studio (Workspace · 3D · Media)',
    office: 'Office (Spreadsheet · Reports · Planning)',
};

let activeApp = null;
let activeBundle = null;
let switching = false;
let starting = false;
let redirected = false;

function resolveBundleFromLocation() {
    const trimmed = location.pathname.replace(/^\/+|\/+$/g, '');
    const parts = trimmed.split('/').filter(Boolean);
    // Strip leading "arc" prefix if present
    const rest = parts[0] === 'arc' ? parts.slice(1) : parts;
    if (rest.length >= 2 && VALID_BUNDLES.has(rest[0].toLowerCase())) {
        return rest[0].toLowerCase();
    }
    const q = new URLSearchParams(location.search).get('bundle');
    if (q && VALID_BUNDLES.has(q.toLowerCase())) {
        return q.toLowerCase();
    }
    return 'core';
}

function showOverlay(message, dark) {
    let overlay = document.getElementById('loading');
    if (!overlay) {
        overlay = document.createElement('div');
        overlay.id = 'loading';
        overlay.setAttribute('role', 'status');
        overlay.setAttribute('aria-live', 'polite');
        overlay.innerHTML = '<div class="spinner"></div><span id="loading-text"></span>';
        document.body.appendChild(overlay);
    }
    overlay.classList.remove('hide');
    overlay.classList.toggle('dark', !!dark);
    const text = document.getElementById('loading-text');
    if (text) text.textContent = message;
}

function hideOverlay() {
    const overlay = document.getElementById('loading');
    if (overlay) {
        requestAnimationFrame(() => {
            overlay.classList.add('hide');
            setTimeout(() => overlay.remove(), 220);
        });
    }
}

function resetCanvas() {
    const oldCanvas = document.getElementById('app');
    if (oldCanvas && oldCanvas.parentNode) {
        const fresh = document.createElement('canvas');
        fresh.id = 'app';
        oldCanvas.parentNode.replaceChild(fresh, oldCanvas);
    }
}

async function mountBundle(bundle) {
    const target = VALID_BUNDLES.has(bundle) ? bundle : 'core';
    const isDark = /[?&](dark=1|theme=dark)\b/i.test(location.search);
    showOverlay(`Loading AwA.Arc · ${BUNDLE_LABELS[target] || target}…`, isDark);

    try {
        if (activeApp) {
            try { activeApp.stop(); } catch { /* ignore */ }
            activeApp = null;
            globalThis.__awauiActiveApp = null;
            resetCanvas();
        }

        const mod = await import(`./bundles/${target}/AwA.Arc.Gallery.NetWasm.mjs`);
        const heapState = (globalThis.__awauiNetWasmHeap = { buf: null, u8: null });
        const app = await mod.open();
        activeApp = app;
        globalThis.__awauiActiveApp = app;
        activeBundle = target;

        globalThis.getDotnetRuntime = () => ({
            localHeapViewU8() {
                if (heapState.buf === null || heapState.buf.byteLength === 0) {
                    app.SyncHeap();
                }
                return heapState.u8;
            },
            async getAssemblyExports(name) {
                if (name === 'AwAUI.Browser') {
                    return { AwAUI: { Browser: { Interop: { BrowserCallbacks: app } } } };
                }
                if (name === 'AwAUI.Rhi.WebGL') {
                    return { AwAUI: { Rhi: { WebGL: { Interop: { WebGLCallbacks: app } } } } };
                }
                return {};
            },
        });

        starting = true;
        redirected = false;
        try {
            await app.start();
        } finally {
            starting = false;
        }
        // The page belongs to another bundle: keep the overlay, __awauiSwitchBundle mounts that one next.
        if (!redirected) hideOverlay();
    } catch (err) {
        console.error(`Failed to start AwA.Arc bundle "${target}":`, err);
        const text = document.getElementById('loading-text');
        if (text) text.textContent = `Failed to load AwA.Arc (${target}). Check console for details.`;
    }
}

globalThis.__awauiSwitchBundle = (bundle, slug, dark) => {
    // A bundle asking to be replaced while it starts is a redirect, which can happen inside a popstate mount too.
    const redirect = starting;
    if (switching && !redirect) return;
    switching = true;
    redirected = redirect;
    const target = VALID_BUNDLES.has(bundle) ? bundle : 'core';
    const nextPath = slug ? `/arc/${target}/${encodeURIComponent(slug)}` : `/arc`;
    const nextSearch = dark ? '?dark=1' : '';
    // Replacing on redirect keeps Back from returning to the short link and bouncing forward again.
    history[redirect ? 'replaceState' : 'pushState'](null, '', `${nextPath}${nextSearch}`);
    setTimeout(async () => {
        // The popstate mount that asked for this redirect has just cleared the flag.
        switching = true;
        try {
            await mountBundle(target);
        } finally {
            switching = false;
        }
    }, 0);
};

window.addEventListener('popstate', () => {
    if (switching) return;
    const nextBundle = resolveBundleFromLocation();
    switching = true;
    mountBundle(nextBundle).finally(() => { switching = false; });
});

window.addEventListener('pagehide', () => {
    if (activeApp) {
        try { activeApp.stop(); } catch { /* ignore */ }
    }
});

mountBundle(resolveBundleFromLocation());

if (/[?&]fps=1\b/i.test(location.search)) {
    const hud = document.createElement('div');
    hud.style.cssText = 'position:fixed;right:10px;bottom:10px;z-index:99999;padding:4px 8px;border-radius:6px;background:rgba(0,0,0,.72);color:#4ade80;font:600 12px/1.2 ui-monospace,monospace;pointer-events:none;font-variant-numeric:tabular-nums;';
    hud.textContent = '-- fps';
    document.body.appendChild(hud);
    let frames = 0;
    let last = performance.now();
    const tick = (now) => {
        frames++;
        const dt = now - last;
        if (dt >= 500) {
            const fps = Math.round((frames * 1000) / dt);
            hud.textContent = `${fps} fps · ${(dt / frames).toFixed(1)} ms`;
            frames = 0;
            last = now;
        }
        requestAnimationFrame(tick);
    };
    requestAnimationFrame(tick);
}
