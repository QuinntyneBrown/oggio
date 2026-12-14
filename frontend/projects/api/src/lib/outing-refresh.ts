import { DestroyRef, inject, signal } from '@angular/core';

// A visible tab left open overnight must not keep a scale-to-zero database awake.
// Track only the instant of the last interaction, scoped to this view.
export function outingRefresh(reload: () => void) {
  const pending = signal(false);
  let lastUse = Date.now();
  const resume = () => {
    if (document.hidden) return;
    lastUse = Date.now();
    if (pending()) {
      pending.set(false);
      reload();
    }
  };
  const controller = new AbortController();
  const options = { signal: controller.signal, passive: true, capture: true };
  for (const event of ['visibilitychange', 'pointerdown', 'keydown', 'wheel'])
    document.addEventListener(event, resume, options);
  window.addEventListener('focus', resume, { signal: controller.signal });
  inject(DestroyRef).onDestroy(() => controller.abort());
  return {
    pending: pending.asReadonly(),
    resume,
    cancel: () => pending.set(false),
    request: () => {
      if (document.hidden || Date.now() - lastUse >= 10 * 60_000) pending.set(true);
      else reload();
    },
  };
}
