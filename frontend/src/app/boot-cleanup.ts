/**
 * Removes leftovers from any previously installed offline/PWA version on this origin:
 * service workers, cache storage and IndexedDB. The current app is API-only and must
 * never serve stale cached assets or local offline data.
 */
export async function clearLegacyOfflineArtifacts(): Promise<void> {
  try {
    if ('serviceWorker' in navigator) {
      const registrations = await navigator.serviceWorker.getRegistrations();
      await Promise.all(registrations.map((registration) => registration.unregister()));
    }
  } catch {
    /* Best effort: continue booting the app. */
  }

  try {
    if ('caches' in window) {
      const keys = await caches.keys();
      await Promise.all(keys.map((key) => caches.delete(key)));
    }
  } catch {
    /* Best effort. */
  }

  try {
    if ('indexedDB' in window) {
      const names =
        typeof indexedDB.databases === 'function'
          ? (await indexedDB.databases()).map((db) => db.name).filter((name): name is string => !!name)
          : ['mytodo', 'mydoto', 'mytodo-offline', 'daymark'];
      await Promise.all(names.map((name) => deleteDatabase(name)));
    }
  } catch {
    /* Best effort. */
  }

  try {
    const keep = new Set(['mydoto-session', 'mydoto-theme']);
    for (const key of Object.keys(localStorage)) {
      if (/^my(?:doto|todo)/i.test(key) && !keep.has(key)) localStorage.removeItem(key);
    }
  } catch {
    /* Best effort. */
  }
}

function deleteDatabase(name: string): Promise<void> {
  return new Promise((resolve) => {
    const request = indexedDB.deleteDatabase(name);
    request.onsuccess = () => resolve();
    request.onerror = () => resolve();
    request.onblocked = () => resolve();
  });
}
