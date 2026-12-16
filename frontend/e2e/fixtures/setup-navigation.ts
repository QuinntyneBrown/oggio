import { expect } from '@playwright/test';
import type { SetupPage } from '../pages/setup';

const copy = {
  about: ['About you', "First, who's this for?"],
  partner: ['Your partner', 'Tell us about your partner'],
  children: ['Children', 'And the children?'],
  faith: ['Faith', 'Does your family follow a faith?'],
  location: ['Where you live', 'Where do you live?'],
  driving: ['Getting about', 'How do you get about?'],
  commitments: ['Weekly plans', 'Anything you do every week?'],
} as const;

export type Group = keyof typeof copy;

export const paths: { home: string; people: Group[] }[] = [
  { home: 'Just me', people: [] },
  { home: 'Me and a partner', people: ['partner'] },
  { home: 'Me and my kids', people: ['children'] },
  { home: 'Me, a partner and kids', people: ['partner', 'children'] },
];

/** Check the same saved group on both sides of the large breakpoint without another navigation. */
export async function expectProgress(setup: SetupPage, group: Group, people: Group[]) {
  const order: Group[] = ['about', ...people, 'faith', 'location', 'driving', 'commitments'];
  const n = order.indexOf(group) + 1;
  const m = order.length;
  const value = Math.max(6, (n * 100) / (m + 1));
  const title = setup.question(copy[group][1]);
  await expect(title).toBeFocused();
  expect(await setup.scrollOffset()).toBe(0);
  await expect(setup.previous).toHaveAccessibleName('Back to the previous question');
  await setup.page.setViewportSize({ width: 991, height: 850 });
  await expect(setup.aside).toBeHidden();
  const bar = setup.progress;
  await expect(bar).toHaveAccessibleName(`Question ${n} of ${m}`);
  await expect(bar).toHaveAttribute('aria-valuemin', '0');
  await expect(bar).toHaveAttribute('aria-valuemax', '100');
  expect(Number(await bar.getAttribute('aria-valuenow'))).toBeCloseTo(value, 5);
  expect(await setup.progressPercent()).toBeCloseTo(value, 1);
  expect(value).toBeLessThan(100);
  await expect(setup.fraction).toHaveText(`${n}/${m}`);
  await expect(setup.fraction).toBeVisible();
  await setup.page.setViewportSize({ width: 1280, height: 850 });
  await expect(setup.aside).toBeVisible();
  await expect(bar).toBeHidden();
  await expect(setup.fraction).toBeHidden();
  await expect(setup.sectionList).toHaveCount(m);
  await expect(setup.currentSection).toHaveCount(1);
  for (const [index, key] of order.entries()) {
    const item = setup.sectionList.nth(index);
    await expect(item).toContainText(copy[key][0]);
    expect(await item.getAttribute('aria-current')).toBe(index + 1 === n ? 'step' : null);
    expect(await item.getAttribute('data-done')).toBe(index + 1 < n ? '' : null);
    const done = item.getByText('(done)', { exact: true });
    await expect(done).toHaveCount(index + 1 < n ? 1 : 0);
    if (index + 1 < n) expect((await done.boundingBox())!.width).toBeLessThanOrEqual(1);
  }
  await expect(setup.count).toHaveText(`${n} of ${m}`);
  await expect(setup.count).toBeVisible();
  await expect(title).toBeFocused();
}
