// Acceptance Test
// Traces to: L2-078, L2-089, L2-114
// Description: Admin buttons, including the small ones, match the shared button sizes.
import { expect, test } from '../fixtures/admin';
import { ButtonAudit } from '../fixtures/buttons';

for (const width of [320, 1280]) {
  test(`sizes the buttons on Admin screens and confirmations at ${width}px`, async ({
    api,
    signIn,
    images,
    home,
    accounts,
  }) => {
    const audit = new ButtonAudit();
    await images.fit(width);
    await images.visit('lanterns');
    await expect(images.empty).toBeVisible();
    await audit.measure(images, 'Empty gallery');
    await images.visit('seashore');
    await images.choose('Child holding a crab');
    await expect(images.detailsHeading).toBeVisible();
    await audit.measure(images, 'Image details');
    await home.open();
    await home.review('Family print workshop');
    await expect(home.confirmation).toBeVisible();
    await audit.measure(home, 'Put it live');
    await accounts.open();
    await accounts.requestRemoval('tom@example.org');
    await expect(accounts.confirmation).toBeVisible();
    await audit.measure(accounts, 'Remove access');
    api.session.me = null;
    await signIn.visit();
    await expect(signIn.google).toBeEnabled();
    await audit.measure(signIn, 'Sign in');
    expect([...audit.kinds]).toEqual(
      expect.arrayContaining([
        'primary',
        'primary small',
        'accent small',
        'secondary',
        'secondary small',
        'ghost',
        'ghost small',
        'danger',
      ]),
    );
  });
}
