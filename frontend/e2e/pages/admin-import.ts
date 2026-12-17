import { AdminPage } from './admin';

export class AdminImport extends AdminPage {
  readonly importLink = this.link('Import events');
  readonly back = this.link('← Sources');
  readonly formatButton = this.button('Format');
  readonly dialog = this.page.getByRole('dialog', { name: 'File format' });
  readonly doneButton = this.dialog.getByRole('button', { name: 'Done' });
  readonly drafts = this.page.getByRole('radio', { name: /Arrive as drafts/ });
  readonly live = this.page.getByRole('radio', { name: /Go live straight away/ });
  readonly template = this.page.getByRole('link', { name: 'Download template' }).first();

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
