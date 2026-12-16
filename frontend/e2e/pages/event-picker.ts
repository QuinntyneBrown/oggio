import { AdminPage } from './admin';

export class EventPickerPage extends AdminPage {
  readonly dialog = this.page.getByRole('dialog');
  readonly tray = this.dialog.getByRole('region', { name: 'Selection' });
  start() {
    return this.button('Choose event').click();
  }
  discard() {
    return this.button('Discard').click();
  }
  choose(title: string) {
    return this.option(title).click();
  }
  act(name: string) {
    return this.action(name).click();
  }
  action(name: string) {
    return this.dialog.getByRole('button', { name, exact: true });
  }
  option(title: string) {
    return this.dialog.getByRole('radio', { name: new RegExp(title) });
  }
}
