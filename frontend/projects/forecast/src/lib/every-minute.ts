import { DestroyRef, inject } from '@angular/core';

/** Checks each minute and whenever someone comes back to the tab, but never while it is hidden. */
export function everyMinute(check: () => void) {
  const run = () => {
    if (!document.hidden) check();
  };
  const timer = setInterval(run, 60_000);
  document.addEventListener('visibilitychange', run);
  inject(DestroyRef).onDestroy(() => {
    clearInterval(timer);
    document.removeEventListener('visibilitychange', run);
  });
}
