// Acceptance Test
// Traces to: L2-078, L2-114
// Description: Admin screens use the same bundled typefaces as the family app.
import { expect, test } from '../fixtures/admin';

for (const width of [390, 1280]) {
  test(`sets every Admin screen in the bundled typefaces at ${width}px`, async ({
    events,
    images,
    home,
    accounts,
  }) => {
    await events.fit(width);
    await events.open();
    await expect(events.rows).toHaveCount(5);
    expect(await events.fonts()).toEqual(['DM Sans swap', 'Fredoka swap']);
    expect(await events.typeProblems()).toEqual([]);
    await images.visit('seashore');
    await expect(images.photos).toHaveCount(3);
    expect(await images.typeProblems()).toEqual([]);
    await home.open();
    await expect(home.live).toBeVisible();
    expect(await home.typeProblems()).toEqual([]);
    await home.select('Family print workshop');
    await expect(home.staged).toBeVisible();
    expect(await home.typeProblems()).toEqual([]);
    await accounts.open();
    await expect(accounts.members).toHaveCount(2);
    expect(await accounts.typeProblems()).toEqual([]);
  });
}
