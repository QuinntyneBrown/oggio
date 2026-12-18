import { AdminTagsPage } from './admin-tags';

/** Oggio Admin › Tags › Manage tags: every tag with its counts, renamed, merged and deleted (L2-398, L2-399). */
export class AdminManageTagsPage extends AdminTagsPage {
  readonly tabs = this.main.getByRole('tablist', { name: 'Tags' });
  readonly finder = this.main.getByRole('searchbox', { name: 'Find a tag' });
  readonly sort = this.main.getByRole('combobox', { name: 'Sort' });
  readonly rows = this.main.locator('ul.taglist > li');
  readonly names = this.rows.locator('.tagrow__name');
  readonly headings = this.main.locator('.taghead > span');
  readonly none = this.main.locator('.tagnone');
  // A confirmation is an alert dialog.
  readonly dialog = this.page.getByRole('dialog').or(this.page.getByRole('alertdialog'));
  readonly name = this.dialog.getByRole('textbox', { name: 'Name' });
  readonly meaning = this.dialog.getByRole('textbox', { name: /What it means/ });
  readonly colours = this.dialog.getByRole('radiogroup', { name: 'Colour' });
  readonly into = this.dialog.getByRole('combobox', { name: 'Merge into' });
  readonly problemSaid = this.dialog.getByRole('alert');
  readonly toastText = this.page.locator('og-toast');

  tab(name: 'Find by tag' | 'Manage tags') {
    return this.tabs.getByRole('tab', { name, exact: true });
  }
  choose(name: 'Find by tag' | 'Manage tags') {
    return this.tab(name).click();
  }
  row(tag: string) {
    return this.rows.filter({ has: this.page.locator('.tagrow__name', { hasText: tag }) }).first();
  }
  chip(tag: string) {
    return this.row(tag).locator('.tag').first();
  }
  rowMeaning(tag: string) {
    return this.row(tag).locator('.tagrow__meaning');
  }
  counts(tag: string) {
    return this.row(tag).locator('.tagrow__count');
  }
  madeBy(tag: string) {
    return this.row(tag).locator('.tagrow__by');
  }
  findTag(words: string) {
    return this.finder.fill(words);
  }
  sortBy(label: string) {
    return this.sort.selectOption({ label });
  }
  openFind(tag: string) {
    return this.row(tag)
      .getByRole('link', { name: `Find ${tag}`, exact: true })
      .click();
  }
  action(tag: string, what: 'Rename or edit' | 'Merge' | 'Delete') {
    const name = what === 'Merge' ? `Merge ${tag} into another tag` : `${what} ${tag}`;
    return this.row(tag).getByRole('button', { name, exact: true });
  }
  start(tag: string, what: 'Rename or edit' | 'Merge' | 'Delete') {
    return this.action(tag, what).click();
  }
  swatch(name: string) {
    return this.colours.getByRole('radio', { name, exact: true });
  }
  pick(name: string) {
    return this.swatch(name).check();
  }
  preview() {
    return this.dialog.locator('.tagpreview .tag');
  }
  rename(to: string) {
    return this.name.fill(to);
  }
  describe(words: string) {
    return this.meaning.fill(words);
  }
  mergeInto(tag: string) {
    return this.into.selectOption({ label: tag });
  }
  dialogButton(name: string) {
    return this.dialog.getByRole('button', { name, exact: true });
  }
  answer(name: string) {
    return this.dialogButton(name).click();
  }
}
