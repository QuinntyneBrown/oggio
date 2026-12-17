// Acceptance Test
// Traces to: L2-012, L2-013, L2-014, L2-015, L2-016, L2-227
// Description: Tell Oggio who lives at home, then complete a whole partner or an ordered set of children.
import { expect, test } from '../fixtures/app';
import { interests } from '../fixtures/setup';
import { peopleSetup, peopleProof } from '../fixtures/setup-people';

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
    expect((await setup.firstName.boundingBox())!.width).toBe(Math.min(384, width - 40));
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
      await expect(setup.alert).toHaveText([
        'Add your first name so we know what to call you.',
        "Choose who's at home.",
      ]);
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

for (const [width, colorScheme] of [
  [320, 'light'],
  [576, 'dark'],
  [1280, 'light'],
] as const) {
  test.describe('Partner at ' + width, () => {
    test.use({ viewport: { width, height: 844 }, colorScheme, reducedMotion: 'reduce' });
    test('one name, a bounded age and optional interests', async ({ setup, page }) => {
      const writes = await peopleSetup(page, 'partner');
      await setup.open('partner');
      await expect(setup.heading('Tell us about your partner')).toBeFocused();
      await expect(
        setup.text('Picks should be fun for both of you, not just the kids.'),
      ).toBeVisible();
      await expect(setup.personName).toHaveAttribute('placeholder', 'e.g. Luca');
      await expect(setup.personName).toHaveAttribute('enterkeyhint', 'next');
      await expect(setup.years).toHaveAccessibleName('How old is your partner?');
      await expect(setup.years).toHaveAttribute('inputmode', 'numeric');
      await expect(setup.years).toHaveAttribute('pattern', '[0-9]*');
      await expect(setup.years).toHaveAttribute('maxlength', '3');
      await expect(setup.years).toHaveAttribute('placeholder', '–');
      await expect(setup.years).toHaveValue('');
      await expect(setup.continue).toBeDisabled();
      await expect(setup.interests('What they enjoy')).toBeVisible();
      await expect(setup.interestCount).toHaveText('Pick any');
      await expect(setup.options).toHaveText(interests);
      await expect(setup.more).toHaveCount(0);
      const box = await setup.personBox();
      expect(box).toMatchObject({ height: 48, gap: 24, row: width >= 576, heading: 0 });
      expect(box.nameWidth).toBeLessThanOrEqual(384);
      expect(box.nameWidth).toBeGreaterThanOrEqual(
        width < 576 ? Math.min(384, box.blockWidth) : 240,
      );
      expect(box.chipRows).toBeGreaterThan(1);
      await setup.personName.fill('Luca');
      await expect(setup.continue).toBeDisabled();
      await expect(setup.years).toHaveAccessibleName('How old is Luca?');
      await expect(setup.interests('What Luca enjoys')).toBeVisible();
      await setup.older.press('Enter');
      await expect(setup.years).toHaveValue('18');
      await expect(setup.younger).toBeDisabled();
      await setup.personName.fill('  ');
      await expect(setup.continue).toBeDisabled();
      await setup.personName.fill('Luca');
      await setup.years.fill('119');
      await setup.older.click();
      await expect(setup.years).toHaveValue('120');
      await expect(setup.older).toBeDisabled();
      // An empty age is only missing. It is an error once Continue asks for it (L2-224).
      await setup.years.fill('');
      await expect(setup.older).toBeEnabled();
      await setup.years.press('Tab');
      await expect(setup.older).toBeFocused();
      await expect(setup.years).not.toHaveAttribute('aria-invalid');
      await expect(setup.alert).toHaveCount(0);
      await expect(setup.continue).toBeDisabled();
      for (const age of ['0', '17', '121', 'abc']) {
        await setup.years.fill(age);
        await expect(setup.years).toHaveValue(age);
        await setup.years.press('Tab');
        await expect(setup.years).toHaveAccessibleDescription('Enter an age from 18 to 120.');
        await expect(setup.alert).toContainText('Enter an age from 18 to 120.');
        await expect(setup.continue).toBeDisabled();
      }
      await setup.years.fill('');
      await setup.years.pressSequentially('3');
      await expect(setup.years).toHaveValue('3');
      await expect(setup.alert).toHaveCount(0);
      await setup.years.pressSequentially('8');
      await expect(setup.years).toHaveValue('38');
      await setup.option('Books').press('Space');
      await expect(setup.interestCount).toHaveText('1 picked');
      await setup.option('Books').press('Space');
      await expect(setup.interestCount).toHaveText('Pick any');
      expect(writes).toEqual([]);
      expect(await setup.accessibilityIssues()).toEqual([]);
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      await peopleProof(page, 'partner-' + width);
      await setup.continue.press('Enter');
      await setup.waitFor('faith');
      expect(writes).toEqual([
        { key: 'PUT /api/steps/partner', body: { name: 'Luca', age: 38, interests: [] } },
      ]);
    });
  });
}

for (const width of [768, 1280]) {
  test(`"+" counts a press on its edge straight after a wrong age at ${width}`, async ({
    page,
    setup,
  }) => {
    await page.setViewportSize({ width, height: 900 });
    await peopleSetup(page, 'partner');
    await setup.open('partner');
    await setup.years.fill('17');
    // The question is centred, so an error here would move "+" away while it is held down.
    const box = (await setup.older.boundingBox())!;
    await page.mouse.move(box.x + box.width / 2, box.y + box.height - 4);
    await page.mouse.down();
    await page.evaluate(
      () => new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done))),
    );
    expect((await setup.older.boundingBox())!.y).toBe(box.y);
    await page.mouse.up();
    await expect(setup.years).toHaveValue('18');
    await expect(setup.years).toBeFocused();
    await expect(setup.alert).toHaveCount(0);
  });
}

test('partner retains an old chip until removed and saves all sixteen choices in order', async ({
  setup,
  page,
}) => {
  const writes = await peopleSetup(page, 'partner', {
    'partner-name': ['Luca'],
    'partner-age': ['38'],
    'partner-interests': ['Folk art'],
  });
  await setup.open('partner');
  await expect(setup.personName).toHaveValue('Luca');
  await expect(setup.years).toHaveValue('38');
  await expect(setup.options).toHaveText([...interests, 'Folk art']);
  await expect(setup.option('Folk art')).toHaveAttribute('aria-pressed', 'true');
  await setup.toggle('Folk art');
  for (const chip of interests) {
    await setup.toggle(chip);
    await expect(setup.option(chip)).toHaveAttribute('aria-pressed', 'true');
  }
  await expect(setup.interestCount).toHaveText('16 picked');
  await setup.next();
  await setup.waitFor('faith');
  expect(writes).toEqual([
    { key: 'PUT /api/steps/partner', body: { name: 'Luca', age: 38, interests } },
  ]);
});

for (const [width, colorScheme] of [
  [320, 'dark'],
  [576, 'light'],
  [992, 'dark'],
  [1200, 'light'],
  [1280, 'light'],
  [1440, 'dark'],
] as const) {
  test.describe('Children at ' + width, () => {
    test.use({ viewport: { width, height: 900 }, colorScheme, reducedMotion: 'reduce' });
    test('ordered cards with inline or split fields, removal and an infant', async ({
      page,
      setup,
    }) => {
      const writes = await peopleSetup(page, 'children');
      await setup.open('children');
      await expect(setup.heading('And the children?')).toBeFocused();
      await expect(
        setup.text('Ages keep picks safe and suitable. Interests make them good.'),
      ).toBeVisible();
      const first = setup.childCards.first();
      await expect(setup.childCards).toHaveCount(1);
      await expect(first).toHaveAccessibleName('New child No interests yet');
      await expect(first).toHaveAttribute('aria-expanded', 'true');
      await expect(setup.removeChild()).toHaveCount(0);
      await expect(setup.continue).toBeDisabled();
      await expect(setup.personName).toHaveAttribute('placeholder', 'e.g. Leo');
      await expect(setup.personName).toHaveAttribute('enterkeyhint', 'next');
      await expect(setup.years).toHaveAccessibleName('How old is this child?');
      await expect(setup.years).toHaveValue('');
      await expect(setup.years).toHaveAttribute('placeholder', '–');
      await expect(setup.younger).toBeDisabled();
      await expect(setup.interests('What they enjoy')).toBeVisible();
      await expect(setup.options).toHaveText(interests);
      await expect(setup.chevrons).toHaveCount(width >= 1200 ? 0 : 1);
      if (width < 1200)
        expect(await setup.childLayout()).toMatchObject({ below: true, beside: false });
      else
        expect(await setup.childLayout()).toMatchObject({
          listWidth: 240,
          beside: true,
          raised: true,
        });
      const box = await setup.personBox();
      // Beside the list of children, name and age fit one row from about 1340 px (L2-227).
      const row = width >= 576 && (width < 1200 || width >= 1340);
      expect(box).toMatchObject({ gap: 24, row, height: 48, heading: 0 });
      expect(box.nameWidth).toBeGreaterThanOrEqual(
        width >= 576 ? 240 : Math.min(384, box.blockWidth),
      );
      expect(box.nameWidth).toBeLessThanOrEqual(384);
      await setup.personName.fill('Leo');
      await setup.older.press('Enter');
      await expect(setup.years).toHaveValue('1');
      await setup.younger.press('Enter');
      await expect(setup.younger).toBeDisabled();
      await setup.years.fill('16');
      await setup.older.click();
      await expect(setup.years).toHaveValue('17');
      await expect(setup.older).toBeDisabled();
      for (const value of ['18', '-1']) {
        await setup.years.fill(value);
        await setup.years.press('Tab');
        await expect(setup.years).toHaveAccessibleDescription('Enter an age from 0 to 17.');
      }
      // A cleared age is an error once Continue asks for it, not before.
      await setup.years.fill('');
      await setup.years.press('Tab');
      await expect(setup.alert).toHaveCount(0);
      await setup.continue.press('Enter');
      await expect(setup.years).toBeFocused();
      await expect(setup.years).toHaveAccessibleDescription('Enter an age from 0 to 17.');
      expect(writes).toEqual([]);
      await setup.years.fill('8');
      await setup.toggle('Swimming');
      await setup.toggle('Books');
      await expect(first).toHaveAccessibleName('Leo, 8 Swimming, Books');
      await expect(setup.initials.first()).toContainText('L');
      await first.press('Enter');
      await expect(first).toHaveAttribute('aria-expanded', 'false');
      await expect(setup.personName).toHaveCount(0);
      if (width >= 1200)
        await expect(setup.text('Pick a child to change their answers.')).toBeVisible();
      await setup.addChild.press('Space');
      await expect(setup.personName).toBeFocused();
      await expect(setup.continue).toBeDisabled();
      await expect(setup.removeChild()).toBeVisible();
      await setup.personName.fill('Ada');
      await setup.years.fill('5');
      await expect(setup.text('Added so far: Leo, 8 · Ada, 5')).toBeVisible();
      await setup.addChild.click();
      await expect(setup.childCards).toHaveCount(3);
      await expect(setup.personName).toBeFocused();
      await expect(setup.personName).toHaveValue('');
      await setup.personName.fill('Rae');
      const remove = setup.removeChild('Rae');
      await expect(remove).toBeVisible();
      await expect(remove).toHaveCSS('background-color', 'rgba(0, 0, 0, 0)');
      await expect(remove).toHaveCSS('border-top-width', '0px');
      expect((await remove.boundingBox())!.height).toBeGreaterThanOrEqual(44);
      await expect(setup.childCards.last()).toHaveAccessibleName('Rae No interests yet');
      await setup.childCards.nth(1).click();
      await setup.removeChild('Ada').click();
      await expect(setup.childCards).toHaveCount(2);
      await expect(first).toHaveAttribute('aria-expanded', 'true');
      await expect(setup.personName).toHaveValue('Leo');
      await expect(setup.pressed).toHaveCount(2);
      expect(writes).toEqual([]);
      expect(await setup.accessibilityIssues()).toEqual([]);
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      await peopleProof(page, 'children-' + width);
      await setup.next();
      await setup.waitFor('faith');
      expect(writes).toEqual([
        {
          key: 'PUT /api/steps/children',
          body: {
            children: [
              { name: 'Leo', age: 8, interests: ['Swimming', 'Books'] },
              { name: 'Rae', age: 0, interests: [] },
            ],
          },
        },
      ]);
    });
  });
}

test('Welcome resumes both saved cards with the partially answered last child open', async ({
  setup,
  page,
  welcome,
}) => {
  const writes = await peopleSetup(page, 'children', {
    'child1-name': ['Leo'],
    'child1-age': ['8'],
    'child1-interests': ['Retired'],
    'child1-more': ['Yes'],
    'child2-name': ['Ada'],
    'child2-age': ['5'],
  });
  await welcome.open();
  await expect(welcome.welcomeBack('Maya')).toBeVisible();
  await expect(welcome.stoppedAt('And the children?')).toBeVisible();
  await welcome.resume();
  await expect(setup.childCards).toHaveCount(2);
  await expect(setup.childCards.last()).toHaveAttribute('aria-expanded', 'true');
  await expect(setup.personName).toHaveValue('Ada');
  await expect(setup.years).toHaveValue('5');
  await expect(setup.option('Retired')).toHaveCount(0);
  await setup.childCards.first().click();
  await expect(setup.option('Retired')).toHaveAttribute('aria-pressed', 'true');
  await setup.toggle('Retired');
  await setup.years.fill('18');
  await setup.childCards.last().click();
  await setup.next();
  await expect(setup.years).toBeFocused();
  await expect(setup.years).toHaveAccessibleDescription('Enter an age from 0 to 17.');
  expect(writes).toEqual([]);
  await setup.years.fill('8');
  await setup.next();
  await setup.waitFor('faith');
  expect(writes[0].body).toEqual({
    children: [
      { name: 'Leo', age: 8, interests: [] },
      { name: 'Ada', age: 5, interests: [] },
    ],
  });
});
