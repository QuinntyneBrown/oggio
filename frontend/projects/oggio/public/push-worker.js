// L2-191: shows Oggio's push and opens Today. It handles nothing else and caches nothing.
self.addEventListener('push', (event) => {
  let pick = {};
  try {
    pick = event.data.json();
  } catch {
    // A push always shows something, as the browser requires.
  }
  event.waitUntil(
    self.registration.showNotification(pick.title || 'Oggio', {
      body: pick.body || '',
      icon: '/apple-touch-icon.png',
      tag: 'oggio-today',
    }),
  );
});

self.addEventListener('notificationclick', (event) => {
  event.notification.close();
  event.waitUntil(
    self.clients.matchAll({ type: 'window' }).then((open) => {
      const today = open.find((client) => new URL(client.url).pathname === '/today');
      return today ? today.focus() : self.clients.openWindow('/');
    }),
  );
});
