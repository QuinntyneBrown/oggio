import type { Locator } from '@playwright/test';

/** The same replacement confirmation opens from either editorial screen. */
export class PublishDialog {
  constructor(readonly root: Locator) {}
  get photo() {
    return this.root.getByRole('img');
  }
  get message() {
    return this.root.getByRole('paragraph');
  }
  get error() {
    return this.root.getByRole('alert');
  }
  get submitButton() {
    return this.root.getByRole('button', { name: 'Put it live' });
  }
  get cancelButton() {
    return this.root.getByRole('button', { name: 'Cancel' });
  }
  get closeButton() {
    return this.root.getByRole('button', { name: 'Close' });
  }
  acceptByKeyboard() {
    return this.submitButton.press('Enter');
  }
  accept() {
    return this.submitButton.click();
  }
  cancel() {
    return this.cancelButton.click();
  }
  close() {
    return this.closeButton.click();
  }
  escape() {
    return this.root.page().keyboard.press('Escape');
  }
}
