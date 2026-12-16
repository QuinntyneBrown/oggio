// Acceptance Test
// Traces to: L2-093
// Description: Save names and plan text that look like markup, reload them and edit them, and check each page shows them as plain text without running or inserting anything.
import { expect, test } from '../fixtures/pages';

const you = '<i>Ada</i>';
const child = '<b>Mia</b>';
const plan = {
  name: '<img src=x onerror=window.__hit=1>',
  where: '<script>window.__hit=1</script> & "Pool"',
};

test('shows saved text as text on every page and keeps it exactly through reload and edit', async ({
  page,
  household,
  plans,
  today,
}) => {
  const hit: string[] = [];
  page.on('dialog', async (dialog) => {
    hit.push(dialog.message());
    await dialog.dismiss();
  });
  // The API setup is the same one the wizard saves, so the pages below start from a finished household.
  const api = page.request;
  expect((await api.post('/api/household')).ok()).toBe(true);
  const answers = {
    about: { name: you, home: 'kids' },
    children: { children: [{ name: child, age: 6, interests: ['Swimming'] }] },
    faith: { faith: null },
    location: { place: 'Toronto' },
    driving: { cars: 1, minutes: 30 },
    commitments: {},
  };
  for (const [key, values] of Object.entries(answers)) {
    const saved = await api.put('/api/steps/' + key, { data: values });
    expect(saved.status(), key).toBe(200);
  }
  const created = await api.post('/api/commitments', {
    data: {
      name: plan.name,
      day: 'Saturday',
      start: '12:08',
      end: '13:00',
      who: child,
      where: plan.where,
    },
  });
  expect(created.status()).toBe(201);

  const inert = async () => {
    expect(
      await page.evaluate(() => (window as unknown as { __hit?: number }).__hit),
    ).toBeUndefined();
    expect(hit).toEqual([]);
    // Text is shown, so none of it became an element.
    await expect(page.locator('main i, main b, main img[src="x"], main script')).toHaveCount(0);
  };

  await page.goto(household.path);
  await expect(household.row(`You ${you}`)).toBeVisible();
  await expect(
    household
      .row(`Children ${child}, 6 · Swimming`)
      .or(page.getByText(child, { exact: false }).first()),
  ).toBeVisible();
  await inert();

  await page.goto('/plans');
  await expect(plans.editor.plan(plan.name)).toBeVisible();
  await expect(page.getByText(plan.where, { exact: false }).first()).toBeVisible();
  await inert();
  await page.reload();
  await expect(plans.editor.plan(plan.name)).toBeVisible();

  // Editing shows the exact characters that were saved, and saving them again changes nothing.
  await plans.editor.change(plan.name);
  await expect(plans.editor.activity).toHaveValue(plan.name);
  await expect(plans.editor.where).toHaveValue(plan.where);
  await plans.editor.save.click();
  await expect(plans.editor.plan(plan.name)).toBeVisible();
  const [saved] = await (await api.get('/api/commitments')).json();
  expect([saved.name, saved.where, saved.who]).toEqual([plan.name, plan.where, child]);
  await inert();

  await page.goto(today.path);
  await expect(page.getByRole('main')).toBeVisible();
  await inert();

  // Rejected values stay rejected: the first name takes letters and no spaces.
  for (const name of ['Ada Rose', '<>']) {
    const invalid = await api.put('/api/steps/about', { data: { name, home: 'kids' } });
    expect(invalid.status()).toBe(400);
    expect((await invalid.json()).errors.name).toEqual(['Enter just a first name.']);
  }
});
