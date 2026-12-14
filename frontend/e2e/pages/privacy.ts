import type { Page } from '@playwright/test';

/**
 * The privacy and deletion dialog. Before a household is finished it opens from Privacy;
 * afterwards from Delete everything on Household.
 */
export class PrivacyDialog {
  constructor(readonly page: Page) {}

  /** Opens the dialog before the household is finished. */
  get privacy() {
    return this.page.getByRole('button', { name: 'Privacy', exact: true });
  }
  /** Opens the dialog once the household is finished. */
  get deleteEverything() {
    return this.page.getByRole('button', { name: 'Delete everything', exact: true });
  }
  get dialog() {
    return this.page.getByRole('dialog');
  }
  get confirmDialog() {
    return this.page.getByRole('dialog', { name: 'Delete your household?' });
  }
  get confirm() {
    return this.dialog.getByRole('button', { name: 'Delete everything', exact: true });
  }
  get deleting() {
    return this.page.getByRole('button', { name: 'Deleting…', exact: true });
  }
  get cancel() {
    return this.page.getByRole('button', { name: 'Cancel', exact: true });
  }
  get error() {
    return this.page.getByRole('alert');
  }
  /** Opens the dialog from Delete everything and confirms. */
  async eraseHousehold() {
    await this.deleteEverything.click();
    await this.confirm.click();
  }
}
