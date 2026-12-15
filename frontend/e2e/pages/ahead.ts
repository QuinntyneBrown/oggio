import { AppScreen } from './app-screen';
import { OutingSearch } from './outing-search';

/** Ahead: the seven-day list and the thirty-day calendar with its confidence help. */
export class AheadPage extends AppScreen {
  readonly path = '/ahead';
  readonly search = new OutingSearch(this.page);

  get periods() {
    return this.page.getByRole('tablist', { name: 'Forecast period' });
  }
  get week() {
    return this.page.getByRole('tab', { name: 'Next 7 days' });
  }
  get month() {
    return this.page.getByRole('tab', { name: 'Next 30 days' });
  }
  get list() {
    return this.page.locator('og-day-list');
  }
  get days() {
    return this.page.getByRole('listitem');
  }
  /** The thirty-day grid, named by its range, such as 13 June to 12 July. */
  calendar(range: string) {
    return this.page.getByRole('group', { name: range });
  }
  get picker() {
    return this.page.locator('og-date-picker');
  }
  /** A calendar date, named by its date and confidence, such as Sunday 14 June: Likely. */
  date(label: string) {
    return this.button(label);
  }
  get detail() {
    return this.page.locator('og-day-panel');
  }
  get howSure() {
    return this.button('How sure?');
  }
  /**
   * How wide each mark in the calendar is drawn, by what it means. The key below names its own
   * marks; a date names its confidence for assistive technology.
   */
  async marks() {
    const widths = (from: string) =>
      this.picker.locator(from).evaluateAll((owners) =>
        owners.map((owner) => ({
          means: (owner.ariaLabel?.split(': ')[1] ?? owner.textContent!).trim(),
          width: owner.querySelector('.cal__dot')!.getBoundingClientRect().width,
        })),
      );
    return { key: await widths('.legend span'), dates: await widths('.cal__day') };
  }
  get help() {
    return this.page.getByRole('dialog', { name: 'How sure are we?' });
  }
  get gotIt() {
    return this.button('Got it');
  }
}
