import type { Page } from '@playwright/test';

/**
 * Decide how the device answers a request for its location. `silent` never answers, and the wait
 * for it is cut from ten seconds to one. Call before opening a page; call again to change the answer.
 */
export async function answerLocation(page: Page, answer: 'found' | 'denied' | 'silent') {
  const apply = (reply: typeof answer) => {
    const device = window as unknown as { locationAnswer: typeof answer; locationReady?: true };
    device.locationAnswer = reply;
    if (device.locationReady) return;
    device.locationReady = true;
    const timeout = AbortSignal.timeout.bind(AbortSignal);
    AbortSignal.timeout = (wait) =>
      timeout(wait === 10000 && device.locationAnswer === 'silent' ? 1000 : wait);
    navigator.geolocation.getCurrentPosition = (found, failed) => {
      const reply = device.locationAnswer;
      // A device answers later, after the page has shown that it is waiting.
      setTimeout(() => {
        if (reply === 'found')
          found({ coords: { latitude: 45.42, longitude: -75.7 } } as GeolocationPosition);
        if (reply === 'denied') failed?.({ code: 1 } as GeolocationPositionError);
      }, 100);
    };
  };
  await page.addInitScript(apply, answer);
  await page.evaluate(apply, answer);
}
