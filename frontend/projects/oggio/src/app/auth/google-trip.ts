/** An attempt lasts ten minutes on the server (L2-161). An older trip to Google is forgotten. */
export const attempt = 600_000;

const key = 'oggio.google-trip';

/** Remembers, for this tab only, when it left for Google. It holds a time and nothing else. */
export function leaveForGoogle() {
  sessionStorage.setItem(key, String(Date.now()));
}

/** True once, on the first page that asks after this tab left for Google within an attempt's life. */
export function backFromGoogle() {
  const left = Number(sessionStorage.getItem(key));
  sessionStorage.removeItem(key);
  return left > 0 && Date.now() - left < attempt;
}
