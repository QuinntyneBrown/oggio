import type { Page } from '@playwright/test';
import { AppScreen } from './app-screen';
import { PrivacyDialog } from './privacy';
import { Screen } from './screen';

/** Household: one row per saved answer, and deleting everything. */
export class HouseholdPage extends AppScreen {
  readonly path = '/household';
  readonly privacy: PrivacyDialog;
  readonly edit: HouseholdEditor;

  constructor(page: Page) {
    super(page);
    this.privacy = new PrivacyDialog(page);
    this.edit = new HouseholdEditor(page);
  }

  get headline() {
    return this.heading('Your household');
  }
  get intro() {
    return this.text("Change an answer and tomorrow's picks follow.");
  }
  /** A saved answer, named by its label and value, such as You Maya. */
  row(name: string) {
    return this.link(name);
  }
  get rows() {
    return this.answers.getByRole('link');
  }
  get answers() {
    return this.page.getByRole('region', { name: 'Your answers', exact: true });
  }
  get saved() {
    return this.status.filter({ hasText: 'Saved. Tomorrow’s picks will follow your new answer.' });
  }
  get ok() {
    return this.button('OK');
  }
  get yourData() {
    return this.page.getByRole('region', { name: 'Your data' });
  }
}

/** The form inside the finished app, separate from the first-time setup wizard. */
export class HouseholdEditor extends Screen {
  get up() {
    return this.link('Your household');
  }
  get back() {
    return this.link('Back to your household');
  }
  get cancel() {
    return this.button('Cancel');
  }
  get save() {
    return this.button('Save changes');
  }
  /** The interest count shown beside the chips; a change is also spoken from a hidden region. */
  count(words: string) {
    return this.page.locator('.count').getByText(words, { exact: true });
  }
  get others() {
    return this.page.getByRole('navigation', { name: 'Your other answers' });
  }
  /** The tinted panel that holds the other answers. */
  get panel() {
    return this.others
      .locator('div')
      .filter({ has: this.page.getByRole('heading') })
      .first();
  }
  /** What went wrong with a save, above the form. */
  get summary() {
    return this.alert.filter({ hasText: /^(Couldn’t save|Some answers need another look)/ });
  }
  get name() {
    return this.page.getByRole('textbox', { name: 'First name', exact: true });
  }
  get yourName() {
    return this.page.getByRole('textbox', { name: 'Your first name', exact: true });
  }
  get age() {
    return this.page.getByRole('textbox', { name: /^How old/ });
  }
  get city() {
    return this.page.getByRole('textbox', { name: 'City or postal code' });
  }
  get distance() {
    return this.page.getByRole('slider');
  }
  child(name: string) {
    return this.page.getByRole('button', { name: new RegExp('^' + name + ',') });
  }
}
