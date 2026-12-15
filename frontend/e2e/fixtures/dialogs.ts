import { expect } from '@playwright/test';
import type { Screen } from '../pages/screen';

/** One full turn in each direction visits every stop once and ends where it began. */
export async function expectCycle(screen: Screen, stops: string[]) {
  expect(await screen.focusName()).toBe(stops[0]);
  const ahead = [...stops.slice(1), stops[0]];
  expect(await screen.tabStops(stops.length)).toEqual(ahead);
  expect(await screen.tabStops(stops.length, 'Shift+Tab')).toEqual([
    ...stops.slice(1).reverse(),
    stops[0],
  ]);
}
