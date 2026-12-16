// Acceptance Test
// Traces to: L2-196
// Description: The initial account reads overlap on a cold phone and a change appears before its PATCH completes.
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';

// Keep wall-clock assertions off a busy shared runner.
if (process.env['OGGIO_MAIL_LOAD'] === '1') {
  test.use({
    complete: true,
    viewport: { width: 390, height: 844 },
    isMobile: true,
    hasTouch: true,
  });
  test('cold account on 4G', async ({ account, page }) => {
    const cdp = await page.context().newCDPSession(page);
    await cdp.send('Network.enable');
    await cdp.send('Network.setCacheDisabled', { cacheDisabled: true });
    await cdp.send('Network.emulateNetworkConditions', {
      offline: false,
      latency: 150,
      downloadThroughput: 200000,
      uploadThroughput: 93750,
      connectionType: 'cellular4g',
    });
    await cdp.send('Emulation.setCPUThrottlingRate', { rate: 4 });
    let count = 0,
      started = false;
    let finish!: () => void;
    const saving = new Promise<void>((resolve) => (finish = resolve));
    let release!: () => void;
    const requested = new Promise<void>((resolve) => (release = resolve));
    await signedIn(page, maya, async (route) => {
      started = true;
      await requested;
      await route.fulfill({ json: maya });
    });
    await page.route('**/api/account/delivery', (route) =>
      route.fulfill({ json: { email: true, pushKey: null } }),
    );
    await page.route('**/api/account/preferences', async (route) => {
      if (route.request().method() === 'PATCH') {
        await saving;
        return route.fulfill({ status: 204 });
      }
      count++;
      release();
      await route.fulfill({
        json: { emailPick: false, emailTime: '07:00', weeklyLookAhead: false },
      });
    });
    await account.open();
    const toggle = page.getByRole('switch', { name: 'Email me today’s pick' });
    await expect(toggle).toBeVisible();
    expect(started).toBe(true);
    expect(count).toBe(1);
    const ms = await toggle.evaluate(
      (el) =>
        new Promise<number>((resolve) => {
          const input = el as HTMLInputElement;
          const t = performance.now();
          input.click();
          const check = () =>
            input.checked && input.getAttribute('aria-busy') === 'true'
              ? resolve(performance.now() - t)
              : requestAnimationFrame(check);
          requestAnimationFrame(check);
        }),
    );
    test.info().annotations.push({ type: 'switch', description: ms + ' ms' });
    console.log('Switch confirmed busy after', ms, 'ms');
    finish();
    expect(ms).toBeLessThanOrEqual(100);
  });
}
