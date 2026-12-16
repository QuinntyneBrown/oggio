import { Screen } from './screen';

export class ExportDownloadPage extends Screen {
  get signIn() {
    return this.page.getByRole('button', { name: 'Continue with Google' });
  }

  hasStoredLink() {
    return this.page.evaluate(() => sessionStorage.getItem('oggio.export-link') !== null);
  }
}
