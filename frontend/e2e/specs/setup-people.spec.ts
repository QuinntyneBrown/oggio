// Acceptance Test
// Traces to: L2-012, L2-013, L2-014, L2-015, L2-016, L2-227
// Description: Tell Oggio who lives at home, then complete a whole partner or an ordered set of children.
import { expect, test } from '../fixtures/app';

const homes = ['Just me', 'Me and a partner', 'Me and my kids', 'Me, a partner and kids'];
for (const width of [390, 576, 1280]) {
  test('About you has the four unselected cards at ' + width, async ({ page, welcome, setup }) => {
    await page.setViewportSize({ width, height: 870 });
    const writes: string[] = [];
    page.on('request', (request) => {
      if (request.method() === 'PUT') writes.push(request.url());
    });
    await welcome.open();
    await welcome.start();
    await expect(setup.title).toHaveText("First, who's this for?");
    await expect(
      setup.text("We'll use your name and who's at home to shape every pick."),
    ).toBeVisible();
    await expect(setup.firstName).toHaveAttribute('placeholder', 'e.g. Maya');
    await expect(setup.firstName).toHaveAttribute('autocomplete', 'given-name');
    const group = setup.choices("Who's at home?");
    await expect(group).toBeVisible();
    expect((await group.boundingBox())!.y).toBeGreaterThan(
      (await setup.firstName.boundingBox())!.y,
    );
    await expect(setup.radios).toHaveCount(4);
    for (const name of homes) await expect(setup.radio(name)).not.toBeChecked();
    await page.evaluate(() => document.fonts.ready);
    expect(await setup.choiceRows()).toEqual(
      width < 576 ? homes.map((name) => [name]) : [homes.slice(0, 2), homes.slice(2)],
    );
    const cards = await setup.homeCards();
    expect(cards.every((card) => !card.tick)).toBe(true);
    if (width < 576) expect(cards.map((card) => card.height)).toEqual([56, 56, 56, 56]);
    else {
      expect(cards.every((card) => card.height > 56 && card.upperRight && !!card.icon)).toBe(true);
      expect(new Set(cards.map((card) => card.icon)).size).toBe(4);
    }
    for (const value of ['', '   ']) {
      await setup.firstName.fill(value);
      await setup.next();
      await expect(setup.alert).toContainText('Add your first name so we know what to call you.');
      await expect(setup.firstName).toBeFocused();
      await expect(setup.firstName).toHaveAccessibleDescription(
        'Add your first name so we know what to call you.',
      );
    }
    await setup.firstName.fill('Ada');
    await setup.next();
    await expect(setup.alert).toContainText("Choose who's at home.");
    await expect(group).toHaveAccessibleDescription("Choose who's at home.");
    await setup.radio(homes[0]).press('Space');
    await expect(setup.radio(homes[0])).toBeChecked();
    await setup.key('ArrowRight');
    await expect(setup.radio(homes[1])).toBeChecked();
    await setup.radio(homes[3]).check();
    await expect(setup.radio(homes[3])).toBeChecked();
    expect((await setup.homeCards()).map((card) => card.tick)).toEqual([false, false, false, true]);
    expect(writes).toEqual([]);
    expect(await setup.accessibilityIssues()).toEqual([]);
  });
}
