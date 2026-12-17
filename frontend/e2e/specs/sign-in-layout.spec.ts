// Acceptance Test
// Traces to: L2-166, L2-167, L2-168
// Description: The sign-in heading and header spacing follow each breakpoint, a press never moves with reduced motion and the busy state is immediate.
import { expect, test } from '../fixtures/pages';
import { SignInPage } from '../pages/sign-in';

for (const [width, side, title] of [
  [360, '20px', '34px'],
  [600, '20px', '34px'],
  [768, '40px', '44px'],
  [992, '40px', '44px'],
  [1199, '40px', '44px'],
  [1200, '56px', '44px'],
] as const) {
  test(`at ${width} px the header has ${side} sides and the heading is ${title}`, async ({
    page,
  }) => {
    const screen = new SignInPage(page);
    await screen.serve();
    await page.setViewportSize({ width, height: 900 });
    await screen.open('sign-up');
    await expect(screen.title).toHaveCSS('font-size', title);
    const header = page.locator('.auth__header');
    await expect(header.locator('.auth__home')).toHaveCSS('text-decoration-line', 'none');
    await expect(header).toHaveCSS('padding-left', side);
    await expect(header).toHaveCSS('padding-right', side);
  });
}

for (const reducedMotion of ['no-preference', 'reduce'] as const) {
  test(`a held Google button with motion ${reducedMotion}`, async ({ page }) => {
    const screen = new SignInPage(page);
    await screen.serve();
    await page.emulateMedia({ reducedMotion });
    await screen.open('sign-in');
    await expect(screen.google).toBeEnabled();
    await screen.google.hover();
    await page.mouse.down();
    const scale = () =>
      screen.google.evaluate((el) => new DOMMatrix(getComputedStyle(el).transform).a);
    if (reducedMotion === 'reduce') await expect.poll(scale).toBe(1);
    else await expect.poll(scale).toBeLessThan(1);
    await page.mouse.up();
  });
}

for (const mode of ['sign-in', 'sign-up'] as const) {
  test(`${mode} shows it is busy within 100 ms of a press`, async ({ page }, info) => {
    const screen = new SignInPage(page);
    await screen.serve({ start: () => new Promise<void>(() => {}) });
    await screen.open(mode);
    await expect(screen.google).toBeEnabled();
    const waited = await screen.google.evaluate(
      (button) =>
        new Promise<number>((resolve) => {
          let pressed = 0;
          new MutationObserver((_, observer) => {
            if (button.getAttribute('aria-busy') !== 'true') return;
            observer.disconnect();
            // The next frame is the first that can show the change.
            requestAnimationFrame(() => resolve(performance.now() - pressed));
          }).observe(button, { attributes: true });
          pressed = performance.now();
          (button as HTMLButtonElement).click();
        }),
    );
    info.annotations.push({ type: 'busy', description: `${waited.toFixed(1)} ms` });
    expect(waited).toBeLessThanOrEqual(100);
  });
}

test('the Google G is decoration and the button is named by its words', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve();
  for (const mode of ['sign-in', 'sign-up'] as const) {
    await screen.open(mode);
    await expect(screen.google.locator('.auth__g')).toHaveAttribute('aria-hidden', 'true');
    await expect(screen.google).toHaveAccessibleName(
      mode === 'sign-in' ? 'Sign in with Google' : 'Sign up with Google',
    );
  }
});

for (const [state, words] of [
  ['cancelled', 'The Google window closed before you finished.'],
  ['error', 'Google sign-in didn’t finish.'],
] as const) {
  test(`the ${state} alert is one announcement with an icon and words`, async ({ page }) => {
    const screen = new SignInPage(page);
    await screen.serve();
    await screen.open('sign-in', `?state=${state}`);
    const alert = page.getByRole('alert');
    await expect(alert).toHaveCount(1);
    await expect(alert).toContainText(words);
    await expect(alert.locator('og-icon svg')).toBeVisible();
    // Never inside another live region, or it would be read twice.
    expect(
      await alert.evaluate((el) =>
        el.parentElement!.closest('[aria-live], [role="status"], [role="alert"], [role="log"]'),
      ),
    ).toBeNull();
  });
}

test('“Sign up with {email}” is at least a 44 px target', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve({ pendingEmail: 'maya.rossi@example.test' });
  await page.setViewportSize({ width: 320, height: 640 });
  await screen.open('sign-in', '?state=no-account');
  const target = (await screen.accept.boundingBox())!;
  expect(Math.min(target.width, target.height)).toBeGreaterThanOrEqual(44);
});
