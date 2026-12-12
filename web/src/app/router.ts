import { useSyncExternalStore } from "react";

/** Uygulamanın üç rotası (spec 0002, User experience → Flow). */
export const LOGIN_PATH = "/giris";
export const REGISTER_PATH = "/kayit";
export const HOME_PATH = "/";

export type Route =
  { name: "login"; returnUrl: string | null; expired: boolean } | { name: "register" } | { name: "app"; path: string };

export function parseRoute(pathname: string, search: string): Route {
  if (pathname === LOGIN_PATH) {
    const params = new URLSearchParams(search);
    const returnUrl = params.get("returnUrl");
    return {
      name: "login",
      returnUrl: returnUrl === null ? null : safeReturnUrl(returnUrl),
      expired: params.get("expired") === "1",
    };
  }
  if (pathname === REGISTER_PATH) return { name: "register" };
  return { name: "app", path: pathname + search };
}

/**
 * Dönüş adresi yalnız uygulamanın kendi yolu olabilir; mutlak adres, "//" ya da "/\" ile başlayan ya da
 * kontrol karakteri taşıyan değer karneye düşer (spec 0002, AC-9). Sunucu da aynı kuralı uygular.
 */
export function safeReturnUrl(value: string | null | undefined): string {
  if (!value || value.length > 2048 || !value.startsWith("/")) return HOME_PATH;
  if (value.startsWith("//") || value.startsWith("/\\")) return HOME_PATH;
  // eslint-disable-next-line no-control-regex
  if (/[\u0000-\u001f\u007f\\]/.test(value)) return HOME_PATH;
  const path = value.split(/[?#]/)[0];
  return path === LOGIN_PATH || path === REGISTER_PATH ? HOME_PATH : value;
}

/** Giriş sayfasının adresi: açılmak istenen sayfa ve oturumun süresi dolduysa S-8 işareti. */
export function loginHref(returnPath: string, expired: boolean): string {
  const params = new URLSearchParams();
  const target = safeReturnUrl(returnPath);
  if (target !== HOME_PATH) params.set("returnUrl", target);
  if (expired) params.set("expired", "1");
  const query = params.toString();
  return query ? `${LOGIN_PATH}?${query}` : LOGIN_PATH;
}

const listeners = new Set<() => void>();

function subscribe(listener: () => void) {
  listeners.add(listener);
  window.addEventListener("popstate", listener);
  return () => {
    listeners.delete(listener);
    window.removeEventListener("popstate", listener);
  };
}

function snapshot() {
  return window.location.pathname + window.location.search;
}

export function navigate(href: string, { replace = false }: { replace?: boolean } = {}) {
  if (replace) window.history.replaceState(null, "", href);
  else window.history.pushState(null, "", href);
  listeners.forEach((listener) => listener());
}

/** Geçerli rota; geri/ileri tuşu ve navigate() ile güncellenir. */
export function useRoute(): Route {
  const href = useSyncExternalStore(subscribe, snapshot);
  const url = new URL(href, "http://uygulama.local");
  return parseRoute(url.pathname, url.search);
}
