import type { FileChooser, Locator } from '@playwright/test';
import { Screen } from './screen';

/** Upload controls are scoped to the dialog so Close cannot target image details. */
export class AdminUpload extends Screen {
  readonly dialog = this.page.getByRole('dialog', { name: 'Upload images' });
  readonly picker = this.dialog.getByLabel('Choose photos');
  readonly prompt = this.dialog.getByRole('button', { name: /Drop photos here, or choose files/ });
  readonly cancelButton = this.dialog.getByRole('button', { name: 'Cancel' });
  readonly closeButton = this.dialog.getByRole('button', { name: 'Close' });
  readonly doneButton = this.dialog.getByRole('button', { name: 'Done' });
  readonly add = this.dialog.getByRole('button', { name: /^Add .*images?$/ });
  readonly entries = this.dialog.getByRole('listitem');

  /** Each result is added here once, so assistive technology reads it once. */
  readonly announcements = this.dialog.getByRole('log', { name: 'Upload results' });
  readonly results = this.announcements.getByRole('paragraph');
  readonly list = this.dialog.getByRole('list');

  entry(name: string) {
    return this.entries.filter({ hasText: name });
  }
  error(name: string) {
    return this.entry(name).getByRole('paragraph');
  }
  added(name: string) {
    return this.entry(name).getByText('Added', { exact: true });
  }
  retryButton(name: string) {
    return this.dialog.getByRole('button', { name: 'Retry ' + name, exact: true });
  }
  retryByKeyboard(name: string) {
    return this.retryButton(name).press('Enter');
  }
  progress(name: string) {
    return this.dialog.getByRole('progressbar', { name, exact: true });
  }
  removeButton(name: string) {
    return this.dialog.getByRole('button', { name: 'Remove ' + name, exact: true });
  }

  async choose(files: Parameters<FileChooser['setFiles']>[0]) {
    const chosen = this.page.waitForEvent('filechooser');
    await this.prompt.press('Enter');
    await (await chosen).setFiles(files);
  }
  remove(name: string) {
    return this.removeButton(name).click();
  }
  drop(files: NonNullable<Parameters<Locator['drop']>[0]['files']>) {
    return this.prompt.drop({ files });
  }
  submit() {
    return this.add.click();
  }
  done() {
    return this.doneButton.click();
  }
  close() {
    return this.closeButton.click();
  }
  cancel() {
    return this.cancelButton.click();
  }
}
