import type { Locator } from '@playwright/test';
import { AdminPage } from './admin';

export class AdminImport extends AdminPage {
  readonly importLink = this.link('Import events');
  readonly back = this.main.getByRole('link', { name: 'Sources', exact: true });
  readonly formatButton = this.button('Format');
  readonly dialog = this.page.getByRole('dialog', { name: 'File format' });
  readonly doneButton = this.dialog.getByRole('button', { name: 'Done' });
  readonly drafts = this.page.getByRole('radio', { name: /Arrive as drafts/ });
  readonly live = this.page.getByRole('radio', { name: /Go live straight away/ });
  readonly template = this.page.getByRole('link', { name: 'Download template' }).first();

  readonly picker = this.page.getByLabel('Choose files');
  readonly zone = this.page.getByRole('heading', { name: 'Drop event files here' });
  readonly target = this.main.locator('.drop');
  readonly notes = this.main.getByRole('complementary', { name: 'What happens' });
  readonly card = this.main.locator('.panel');
  readonly problem = this.page.getByRole('alert');
  readonly progress = this.page.getByRole('progressbar');
  readonly cancelButton = this.button('Cancel');
  readonly retryButton = this.button('Retry');
  readonly again = this.button('Choose more files');
  readonly found = this.page.getByRole('heading', { name: /accepted$/ });
  result(name: string) {
    return this.page.getByRole('listitem').filter({ hasText: name });
  }
  readonly cancelled = this.text('Upload cancelled. Nothing was imported.');

  choose(name: string, bytes: number | string) {
    const buffer = typeof bytes === 'string' ? Buffer.from(bytes) : Buffer.alloc(bytes, ' ');
    return this.picker.setInputFiles({ name, mimeType: 'application/json', buffer });
  }
  drop(...names: string[]) {
    const files = names.map((name) => ({
      name,
      mimeType: 'application/json',
      buffer: Buffer.from('[{}]'),
    }));
    return this.zone.drop({ files });
  }
  readonly history = this.main.getByRole('region', { name: 'Upload history' });
  readonly uploads = this.history.getByRole('listitem');
  readonly range = this.history.locator('.range');
  readonly columns = this.history.locator('.columns');
  readonly earlier = this.history.getByRole('button', { name: 'Previous page' });
  readonly later = this.history.getByRole('button', { name: 'Next page' });
  readonly words = this.history.getByRole('searchbox', { name: 'Search uploads' });
  upload(name: string) {
    return this.uploads.filter({ hasText: name });
  }
  find(words: string) {
    return this.words.fill(words);
  }
  narrow(status: string) {
    return this.history.getByRole('combobox', { name: 'Status' }).selectOption(status);
  }
  clearFilters() {
    return this.history.getByRole('button', { name: 'Clear filters' }).click();
  }
  turn(way: 'Next' | 'Previous') {
    return this.history.getByRole('button', { name: way + ' page' }).click();
  }
  option(radio: Locator) {
    return this.main.locator('label').filter({ has: radio });
  }
  /** Hold files over the target, without letting go. */
  hover() {
    return this.target.dispatchEvent('dragenter');
  }
  cancel() {
    return this.cancelButton.click();
  }
  reloadHistory() {
    return this.history.getByRole('button', { name: 'Try again' }).click();
  }
  retry() {
    return this.retryButton.click();
  }
  chooseAnother() {
    return this.again.click();
  }
  /** Lose the connection for the next part, as a dropped network does. */
  dropNextPart() {
    return this.page.route('**/imports/*/parts/*', (route) => route.abort('connectionfailed'), {
      times: 1,
    });
  }
  /** Keep the next part waiting until the returned function is called. */
  async holdNextPart() {
    let release!: () => void;
    const wait = new Promise<void>((done) => (release = done));
    await this.page.route(
      '**/imports/*/parts/*',
      async (route) => {
        await wait;
        await route.fallback();
      },
      { times: 1 },
    );
    return release;
  }
  openFromSources() {
    return this.importLink.click();
  }
  chooseLive() {
    return this.live.check();
  }
  openFormatByKeyboard() {
    return this.formatButton.press('Enter');
  }
  closeFormat() {
    return this.doneButton.click();
  }
  goBack() {
    return this.back.click();
  }
  async downloadTemplate() {
    const download = this.page.waitForEvent('download');
    await this.template.click();
    return (await download).suggestedFilename();
  }
}
