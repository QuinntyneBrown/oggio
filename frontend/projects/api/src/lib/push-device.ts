/** L2-185: this browser's own Web Push subscription. It belongs to one device, not to the account. */
const worker = '/push-worker.js';

export function pushSupported(view: Window | null) {
  return !!(
    view?.isSecureContext &&
    'Notification' in view &&
    'PushManager' in view &&
    'serviceWorker' in view.navigator
  );
}

/** The subscription this browser holds now. Asking registers nothing (L2-191). */
export async function pushSubscription(view: Window) {
  const registration = await view.navigator.serviceWorker.getRegistration();
  return (await registration?.pushManager.getSubscription()) ?? null;
}

/** Registers the worker, only when the family turns notifications on. */
export async function subscribePush(view: Window, key: string) {
  await view.navigator.serviceWorker.register(worker);
  const registration = await view.navigator.serviceWorker.ready;
  return registration.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: key });
}

/** Signing out leaves a shared computer with no subscription (L2-185). */
export async function dropPushSubscription(view: Window | null) {
  if (!view || !pushSupported(view)) return;
  try {
    await (await pushSubscription(view))?.unsubscribe();
  } catch {
    // The server has already forgotten it with the session.
  }
}
