import { expect } from '@playwright/test';
import type { Screen } from '../pages/screen';

export const motionChoices = ['no-preference', 'reduce'] as const;
type Choice = (typeof motionChoices)[number];

/**
 * Checks how `element` came into view. With no preference it eases in over 220 to 260 ms.
 * With reduced motion nothing but opacity may change anywhere on the page.
 */
export async function expectEntrance(screen: Screen, element: string, choice: Choice) {
  if (choice === 'reduce') {
    expect(await screen.motionStyle(element), element + ' stays still').toEqual({
      animation: 'none',
      transition: 'none',
    });
    const moved = await screen.motion();
    expect(moved.filter(({ changes }) => changes.some((change) => change !== 'opacity'))).toEqual(
      [],
    );
    return;
  }
  const seen: Awaited<ReturnType<Screen['motion']>> = [];
  await expect
    .poll(async () => {
      seen.push(...(await screen.motion()));
      return seen.map((item) => item.element);
    })
    .toContain(element);
  const { duration, easing, changes } = seen.find((item) => item.element === element)!;
  expect(duration, element + ' duration').toBeGreaterThanOrEqual(220);
  expect(duration, element + ' duration').toBeLessThanOrEqual(260);
  expect(easing).toBe('cubic-bezier(0.23, 1, 0.32, 1)');
  expect(changes).toContain('opacity');
}
