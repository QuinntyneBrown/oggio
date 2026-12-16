/** L2-172: retire only account data. The household, plan drafts and preferences stay. */
export async function clearAccountData(view: Window | null, photo?: string | null) {
  if (!view) return;
  try {
    const storage = view.sessionStorage;
    for (const key of Object.keys(storage)) {
      if (/^(oggio|draft)\.account(\.|$)/.test(key)) storage.removeItem(key);
    }
  } catch {
    // Browsers can block access to session storage independently of Cache Storage.
  }
  try {
    const caches = view.caches;
    if (!caches) return;
    await Promise.allSettled(
      (await caches.keys()).map(async (name) => {
        const cache = await caches.open(name);
        for (const request of await cache.keys()) {
          const url = new URL(request.url);
          const endpoint =
            url.origin === view.location.origin &&
            /^\/api\/(account|auth)(\/|$)/.test(url.pathname);
          if (endpoint || request.url === photo) await cache.delete(request, { ignoreVary: true });
        }
      }),
    );
  } catch {
    // Denied cache access cannot undo a completed sign-out.
  }
}
