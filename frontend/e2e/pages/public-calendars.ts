import { Screen } from './screen';

/** Public calendars, on their own at /explore or opened from outing search in Ahead. */
export class PublicCalendars extends Screen {
  readonly path = '/explore';

  open() {
    return this.page.goto(this.path);
  }
  get picker() {
    return this.page.getByRole('region', { name: 'Public calendars' });
  }
  get area() {
    return this.picker.getByRole('combobox', { name: 'Area' });
  }
  get calendar() {
    return this.picker.getByRole('combobox', { name: 'Calendar', exact: true });
  }
  get check() {
    return this.picker.getByRole('button', { name: 'Check calendars' });
  }
  get cancel() {
    return this.picker.getByRole('button', { name: 'Cancel' });
  }
  get change() {
    return this.button('Change calendar');
  }
  /** The closed sections of the picker, by what they say. */
  section(name: string) {
    return this.picker.locator('summary').filter({ hasText: name });
  }
  get sections() {
    return this.picker.locator('summary');
  }
  get file() {
    return this.picker.getByLabel('Calendar files');
  }
  get links() {
    return this.picker.getByRole('link');
  }
  /** Which calendars were read, and any that failed or were cut short. */
  get summary() {
    return this.page.locator('og-discover header');
  }
  get outcome() {
    return this.page.locator('.outcome');
  }
  get results() {
    return this.page.getByRole('article');
  }
  /** Credits under the results that some publishers ask for. */
  get credits() {
    return this.page.locator('.ottawa-credit').getByRole('link');
  }
  /** Open a saved file that holds this text. */
  load(text: string, name = 'calendar.json') {
    return this.file.setInputFiles({
      name,
      mimeType: 'application/json',
      buffer: Buffer.from(text),
    });
  }
}
