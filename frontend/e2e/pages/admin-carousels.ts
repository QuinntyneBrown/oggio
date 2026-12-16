import { AdminPage } from './admin';
import { expect } from '@playwright/test';

export class AdminCarouselsPage extends AdminPage {
  readonly name = this.page.getByRole('textbox', { name: /^Title/ });
  readonly note = this.page.getByRole('textbox', { name: /^Note/ });
  readonly preview = this.page.getByRole('region', { name: 'As families see it' });
  readonly create = this.link('New carousel');
  readonly add = this.button('Add events');
  readonly picker = this.page.getByRole('dialog', { name: 'Add events' });
  readonly options = this.picker.getByRole('checkbox');
  readonly rows = this.main.getByRole('listitem');
  readonly picks = this.main.getByRole('list', { name: 'Selected events' }).getByRole('listitem');
  readonly selectedTitles = this.picks.locator('strong');
  readonly summary = this.main.getByRole('alert').filter({ hasText: /Check \d+ things?\./ });
  readonly search = this.picker.getByRole('searchbox');

  readonly dialog = this.page.getByRole('alertdialog');
  readonly stage = this.main.locator('.page-heading .chip');
  readonly titles = this.main.getByRole('listitem').locator('strong');

  menu(title: string) {
    return this.button('Actions for ' + title);
  }
  async pick(title: string, action: string) {
    await this.menu(title).click();
    await this.page.getByRole('menuitem', { name: action, exact: true }).click();
  }
  rowOptions(title: string) {
    return this.menu(title)
      .click()
      .then(() => this.page.getByRole('menuitem'));
  }
  confirm(action: string) {
    return this.dialog.getByRole('button', { name: action, exact: true }).click();
  }
  toast(message: string) {
    return this.text(message);
  }
  undo() {
    return this.button('Undo').click();
  }
  drag(title: string, onto: string) {
    const handle = (name: string) => this.rows.filter({ hasText: name }).locator('.handle');
    return handle(title).dragTo(this.rows.filter({ hasText: onto }));
  }
  act(action: string) {
    return this.button(action).click();
  }
  filter(tab: string) {
    return this.page.getByRole('tab', { name: new RegExp('^' + tab) }).click();
  }
  find(query: string) {
    return this.search.fill(query);
  }
  async dates(start: string, end: string) {
    await this.page.getByLabel(/^Show from/).fill(start);
    await this.page.getByLabel(/^Show until/).fill(end);
  }

  start() {
    return this.create.click();
  }
  choose(kind: string) {
    return this.page.getByRole('radio', { name: new RegExp('^' + kind) }).check();
  }
  rename(title: string) {
    return this.name.fill(title);
  }
  annotate(note: string) {
    return this.note.fill(note);
  }
  saveNew() {
    return this.button('Save draft').click();
  }
  expectSavedUrl() {
    return expect(this.page).toHaveURL(/\/carousels\/[a-f0-9-]{36}$/);
  }
  save() {
    return this.button('Save changes').click();
  }
  row(title: string) {
    return this.main.getByRole('link').filter({ has: this.text(title) });
  }
  edit(title: string) {
    return this.row(title).click();
  }
  returnToList() {
    return this.link('Back to Carousels').click();
  }
  setRule(rule: string) {
    return this.page.getByRole('combobox', { name: /^Rule/ }).selectOption({ label: rule });
  }
  setSignal(signal: string) {
    return this.page.getByRole('combobox', { name: /^Signal/ }).selectOption({ label: signal });
  }
  openPicker() {
    return this.add.click();
  }
  event(name: string) {
    return this.picker.getByRole('checkbox', { name: new RegExp(name) });
  }
  tick(name: string) {
    return this.event(name).click();
  }
  apply(count: number) {
    return this.button(count === 1 ? 'Add 1 event' : 'Add ' + count + ' events').click();
  }
}
