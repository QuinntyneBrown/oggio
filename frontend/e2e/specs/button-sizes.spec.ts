// Acceptance Test
// Traces to: L2-078, L2-089
// Description: Every button style is a pill with a 15px semibold label and a full-size target.
import { expect, test } from '../fixtures/app';
import { ButtonAudit } from '../fixtures/buttons';
import { openResults } from '../fixtures/events';
import { test as pages } from '../fixtures/pages';
import { openToday } from '../fixtures/today';

for (const width of [320, 390, 1280]) {
  test(`sizes the buttons on Welcome and in setup at ${width}px`, async ({
    welcome,
    setup,
    explore,
    page,
  }) => {
    const audit = new ButtonAudit();
    await page.setViewportSize({ width, height: 900 });
    await welcome.open();
    await expect(welcome.findEvents).toBeVisible();
    await audit.measure(welcome, 'Welcome');
    await welcome.start();
    await expect(setup.answer).toBeVisible();
    await audit.measure(setup, 'First name');
    await openResults(explore);
    await audit.measure(explore, 'Explore');
    expect([...audit.kinds]).toEqual(expect.arrayContaining(['accent', 'primary']));
  });

  // A pick strip keeps its listing link in the ⋯ menu and uses the compact add pill (L2-237),
  // so Today's buttons are those of a day that could not be checked.
  pages(`sizes the buttons on Today at ${width}px`, async ({ page, today }) => {
    await page.setViewportSize({ width, height: 900 });
    await openToday(page, 'error');
    await new ButtonAudit().measure(today, 'Today');
  });

  test.describe('completed household', () => {
    test.use({ complete: true });

    test(`sizes the buttons on tabs and dialogs at ${width}px`, async ({
      plans,
      household,
      page,
    }) => {
      const audit = new ButtonAudit();
      await page.setViewportSize({ width, height: 900 });
      for (const path of ['/ahead', '/plans', '/household']) {
        await page.goto(path);
        await expect(plans.title).toBeVisible();
        await expect(page.locator('[aria-busy="true"]')).toHaveCount(0);
        // Ahead has no button until its days arrive.
        await expect(page.getByRole('main').getByRole('button').first()).toBeVisible();
        await audit.measure(plans, path);
      }
      await household.privacy.deleteEverything.click();
      await expect(household.privacy.confirm).toBeVisible();
      await audit.measure(household, 'Delete everything');
      expect([...audit.kinds]).toEqual(expect.arrayContaining(['primary', 'danger']));
    });
  });
}
