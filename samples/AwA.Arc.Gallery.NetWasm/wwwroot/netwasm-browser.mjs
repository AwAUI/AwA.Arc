// 直接复用 AwAUI.Browser 原始 JS 胶水，补齐 location.search 查询辅助。
export * from '../../../../AwAUI/src/Browser/AwAUI.Browser/wwwroot/awaui-browser.js';

export function getLocationSearch() {
    return typeof location !== 'undefined' && typeof location.search === 'string'
        ? location.search
        : '';
}

export function getLocationPathname() {
    return typeof location !== 'undefined' && typeof location.pathname === 'string'
        ? location.pathname
        : '';
}

export function pushRoutePath(path) {
    if (typeof history !== 'undefined' && typeof location !== 'undefined' && path) {
        const search = location.search || '';
        if (location.pathname !== path) {
            history.pushState(null, '', path + search);
        }
    }
}

export async function fetchAssetBytes(url) {
    const res = await fetch(url);
    if (!res.ok) {
        throw new Error(`Failed to fetch asset ${url}: ${res.status}`);
    }
    return new Uint8Array(await res.arrayBuffer());
}

export function switchBundle(bundle, slug, dark) {
    if (typeof globalThis.__awauiSwitchBundle === 'function') {
        globalThis.__awauiSwitchBundle(bundle, slug, dark);
    }
}
