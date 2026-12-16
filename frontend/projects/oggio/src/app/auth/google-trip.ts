import { InjectionToken } from '@angular/core';

/** An attempt lasts ten minutes on the server (L2-161). An older trip to Google is forgotten. */
export const attempt = 600_000;

const key = 'oggio.google-trip';

/** Remembers, for this tab only, when it left for Google. It holds a time and nothing else. */
export function leaveForGoogle() {
  try {
    sessionStorage.setItem(key, String(Date.now()));
  } catch {
    // The optional arrival timestamp must never block a Google redirect.
  }
}

/** The shell and initial route share a single consumption of the tab's timestamp. */
export const googleArrival = new InjectionToken<boolean>('Google arrival', {
  factory: backFromGoogle,
});

/** True once, on the first page that asks after this tab left for Google within an attempt's life. */
export function backFromGoogle() {
  try {
    const left = Number(sessionStorage.getItem(key));
    sessionStorage.removeItem(key);
    return left > 0 && Date.now() - left < attempt;
  } catch {
    // A privacy setting may deny session storage even on the first anonymous page.
    return false;
  }
}
