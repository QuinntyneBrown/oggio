import { expect } from '@playwright/test';
import type { Screen } from '../pages/screen';

/** Measures the buttons on each screen a test visits and remembers which kinds it met. */
export class ButtonAudit {
  readonly kinds = new Set<string>();

  async measure(screen: Screen, place: string) {
    const buttons = await screen.buttons();
    expect(buttons.length, place + ' shows a button').toBeGreaterThan(0);
    for (const { kind } of buttons) this.kinds.add(kind);
    expect({ place, broken: buttons.filter((button) => button.problems.length) }).toEqual({
      place,
      broken: [],
    });
  }
}
