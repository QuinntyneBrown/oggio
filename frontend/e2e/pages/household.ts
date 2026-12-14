import type { Page } from '@playwright/test';
import { AppScreen } from './app-screen';
import { PrivacyDialog } from './privacy';

/** Household: one row per saved answer, and deleting everything. */
export class HouseholdPage extends AppScreen {
  readonly path = '/household';
  readonly privacy: PrivacyDialog;

  constructor(page: Page) {
    super(page);
    this.privacy = new PrivacyDialog(page);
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
    return this.main.getByRole('link');
  }
  get yourData() {
    return this.page.getByRole('region', { name: 'Your data' });
  }
}
