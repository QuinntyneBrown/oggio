// Acceptance Test
// Traces to: L2-079, L2-080, L2-109, L2-114
// Description: Admin uses the same dark palette and logo as the family app.
import { expect, test } from '../fixtures/admin';
import { expectLogo, expectTheme } from '../fixtures/theme';

for (const width of [390, 1280]) {
  test(`paints Admin for Dark, Auto and Light at ${width}px`, async ({ api, shell, signIn }) => {
    await shell.fit(width);
    await shell.useDeviceTheme('light');
    await shell.open('/events');
    await expectTheme(shell, 'light');
    if (width < 768) await shell.openAccount();
    await shell.setTheme('Dark');
    await expectTheme(shell, 'dark');
    await shell.setTheme('Auto');
    await expectTheme(shell, 'light');
    await shell.useDeviceTheme('dark');
    await expectTheme(shell, 'dark');
    await shell.setTheme('Light');
    await expectTheme(shell, 'light');
    await shell.setTheme('Auto');
    api.session.me = null;
    await signIn.visit();
    await expect(signIn.google).toBeEnabled();
    await expectLogo(signIn, 'dark');
  });
}
