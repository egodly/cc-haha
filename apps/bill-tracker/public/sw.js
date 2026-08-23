// Minimal service worker: cache the app shell so the PWA launches offline.
// API calls (/api/*) and images always go to the network.
const CACHE = "bill-tracker-v1";
const SHELL = [
  "/",
  "/index.html",
  "/confirm.html",
  "/styles.css",
  "/app.js",
  "/confirm.js",
  "/manifest.webmanifest",
  "/icons/icon.svg",
  "/icons/icon-192.png",
  "/icons/icon-512.png",
  "/icons/apple-touch-icon.png",
];

self.addEventListener("install", (e) => {
  e.waitUntil(caches.open(CACHE).then((c) => c.addAll(SHELL)).then(() => self.skipWaiting()));
});

self.addEventListener("activate", (e) => {
  e.waitUntil(
    caches.keys().then((keys) =>
      Promise.all(keys.filter((k) => k !== CACHE).map((k) => caches.delete(k)))
    ).then(() => self.clients.claim())
  );
});

self.addEventListener("fetch", (e) => {
  const url = new URL(e.request.url);
  if (e.request.method !== "GET") return;
  // Never cache API or uploaded images — always fresh.
  if (url.pathname.startsWith("/api/") || url.pathname.startsWith("/images/")) return;
  // Cache-first for the static shell, with a network fallback that refreshes the cache.
  e.respondWith(
    caches.match(e.request).then(
      (hit) =>
        hit ||
        fetch(e.request).then((res) => {
          const copy = res.clone();
          caches.open(CACHE).then((c) => c.put(e.request, copy)).catch(() => {});
          return res;
        })
    )
  );
});
