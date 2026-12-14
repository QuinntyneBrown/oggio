// Acceptance Test
// Traces to: L2-001, L2-009, L2-012, L2-013, L2-072, L2-086
// Description: Read Welcome before creating a household, then enter a name and choose who lives at home.
import { test } from '../fixtures/app';
import { expect } from '@playwright/test';

test('waits for Get started and shows an accessible responsive welcome', async ({ home, page }) => {
  const requests: string[] = [];
  page.on('request', (req) => {
    if (req.url().endsWith('/api/household')) requests.push(req.method());
  });
  await home.open();
  await expect(home.heading('One good thing to do today, picked for your family.')).toBeVisible();
  await expect(home.brand).toBeVisible();
  await expect(
    home.plan(
      "Answer a few questions once. Each morning we check what's on nearby and keep only what fits your people and your plans.",
    ),
  ).toBeVisible();
  await expect(home.plan('No sign-up. About three minutes.')).toBeVisible();
  const start = home.button('Get started');
  expect((await start.boundingBox())!.y).toBeGreaterThan((844 * 2) / 3);
  expect(await home.accessibilityIssues()).toEqual([]);
  await page.setViewportSize({ width: 1024, height: 800 });
  await expect(home.plan('Your daily pick')).toBeVisible();
  await expect(home.plan('Verified today')).toHaveCount(0);
  await expect(page.getByRole('complementary')).toHaveCSS('height', '800px');
  expect(requests).toEqual(['GET']);
  await start.click();
  await expect(home.heading("First, who's this for?")).toBeFocused();
  expect(requests).toEqual(['GET', 'POST']);
  await expect(page.getByText('Setting up your household')).toBeVisible();
  await expect(home.plan('1 of 5')).toBeVisible();
  await expect(page.getByRole('listitem')).toHaveCount(5);
  await expect(home.answer).toHaveAccessibleName('Your first name');
  await expect(home.answer).toHaveAttribute('placeholder', 'e.g. Maya');
  await expect(home.answer).toHaveAttribute('autocomplete', 'given-name');
  await home.enter(' ');
  await expect(page.getByRole('alert')).toContainText('Add your first name');
  await home.enter('Maya');
  await expect(home.heading("Who's at home?")).toBeVisible();
  const choices = page.getByRole('radio');
  await expect(choices).toHaveCount(4);
  for (const width of [320, 576, 1024]) {
    await page.setViewportSize({ width, height: 800 });
    const first = await choices.first().boundingBox();
    const second = await choices.nth(1).boundingBox();
    expect(first!.y === second!.y).toBe(width >= 576);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  }
});
