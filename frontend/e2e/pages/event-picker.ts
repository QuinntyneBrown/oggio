import { AdminPage } from './admin';

export class EventPickerPage extends AdminPage {
  readonly dialog = this.page.getByRole('dialog');
  readonly tray = this.dialog.getByRole('region', { name: 'Selection' });
  readonly query = this.dialog.getByRole('textbox', { name: 'Event query' });
  readonly results = this.dialog.getByRole('list', { name: 'Event results' }).getByRole('listitem');
  async filter(key: string, op: string, value: string) {
    const field = this.dialog.getByRole('combobox', { name: 'Filter field', exact: true });
    if (!(await field.isVisible()))
      await this.dialog.getByText('Filter events', { exact: true }).click();
    await field.selectOption(key);
    await this.dialog.getByRole('combobox', { name: 'Comparison', exact: true }).selectOption(op);
    await this.dialog.getByLabel('Filter value', { exact: true }).fill(value);
    await this.act('Add filter');
  }
  async run(query: string) {
    await this.query.fill(query);
    await this.act('Apply query');
  }
  nameSearch(name: string) {
    return this.dialog.getByRole('textbox', { name: 'Search name' }).fill(name);
  }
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
