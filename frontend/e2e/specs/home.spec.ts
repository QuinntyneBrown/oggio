// Acceptance Test
// Traces to: L2-001, L2-009, L2-012, L2-013, L2-072, L2-086
// Description: Read Welcome before creating a household, then enter a name and choose who lives at home.
import { expect, test } from '../fixtures/app';

test('waits for Get started and shows an accessible responsive welcome', async ({
  welcome,
  setup,
  page,
}) => {
  const requests: string[] = [];
  page.on('request', (req) => {
    if (req.url().endsWith('/api/household')) requests.push(req.method());
  });
  await welcome.open();
  await expect(welcome.headline).toBeVisible();
  await expect(welcome.brand).toBeVisible();
  await expect(
    welcome.text(
      "Answer a few questions once. Each morning we check what's on nearby and keep only what fits your people and your plans.",
    ),
  ).toBeVisible();
  await expect(welcome.text('No sign-up. About three minutes.')).toBeVisible();
  expect((await welcome.getStarted.boundingBox())!.y).toBeGreaterThan((844 * 2) / 3);
  expect(await welcome.accessibilityIssues()).toEqual([]);
  await page.setViewportSize({ width: 1024, height: 800 });
  await expect(welcome.text('Your daily pick')).toBeVisible();
  await expect(welcome.text('Verified today')).toHaveCount(0);
  await expect(welcome.aside).toHaveCSS('height', '800px');
  expect(await welcome.accessibilityIssues()).toEqual([]);
  expect(requests).toEqual(['GET']);
  await welcome.start();
  await expect(setup.question("First, who's this for?")).toBeFocused();
  expect(requests).toEqual(['GET', 'POST']);
  await expect(page.getByText('Setting up your household')).toBeVisible();
  await expect(setup.text('1 of 5')).toBeVisible();
  await expect(setup.sections).toHaveCount(5);
  await expect(setup.answer).toHaveAccessibleName('Your first name');
  await expect(setup.answer).toHaveAttribute('placeholder', 'e.g. Maya');
  await expect(setup.answer).toHaveAttribute('autocomplete', 'given-name');
  await setup.enter(' ');
  await expect(setup.alert).toContainText('Add your first name');
  await setup.enter('Maya');
  await expect(setup.question("Who's at home?")).toBeVisible();
  const choices = setup.radios;
  await expect(choices).toHaveCount(4);
  for (const width of [320, 576, 1024]) {
    await page.setViewportSize({ width, height: 800 });
    const first = await choices.first().boundingBox();
    const second = await choices.nth(1).boundingBox();
    expect(first!.y === second!.y).toBe(width >= 576);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  }
});
