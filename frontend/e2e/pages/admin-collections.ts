import type { Locator } from '@playwright/test';
import { expect } from '@playwright/test';
import { AdminPage } from './admin';

export class AdminCollectionsPage extends AdminPage {
  readonly featuredChoice = this.page.getByRole('combobox', {
    name: 'Featured on the Collections page',
  });
  readonly featuredOptions = this.featuredChoice.getByRole('option');
  readonly orderList = this.page
    .getByRole('region', { name: 'Order of the others' })
    .getByRole('listitem');
  moveOther(name: string, way: 'up' | 'down') {
    return this.page.getByRole('button', { name: 'Move ' + name + ' ' + way }).click();
  }
  readonly featuredNote = this.page.getByRole('status').filter({ hasText: /leads the/ });
  readonly create = this.button('New collection');
  readonly rows = this.main.getByRole('listitem');
  readonly names = this.rows.getByRole('heading');
  readonly filters = this.page.getByRole('group', { name: 'Show' });
  readonly search = this.page.getByRole('searchbox', { name: 'Find a collection' });
  readonly dialog = this.page.getByRole('dialog', { name: 'New collection' });
  readonly name = this.dialog.getByRole('textbox', { name: 'Name' });
  readonly filterButtons = this.filters.getByRole('button');
  readonly failure = this.dialog.getByRole('alert');
  readonly noneYet = this.page.getByRole('heading', { name: 'No collections yet' });
  readonly moreTab = this.page.locator('summary');
  readonly moreMenu = this.page.locator('.more-menu');
  readonly moreLinks = this.moreMenu.getByRole('link');
  readonly visibleTabs = this.page
    .getByRole('navigation', { name: 'Admin' })
    .locator('a, summary')
    .filter({ visible: true });

  labelSize(tab: Locator) {
    return tab.evaluate((element) => parseFloat(getComputedStyle(element).fontSize));
  }
  /** How far down each tab's icon sits. A label that breaks onto two lines pushes its icon up. */
  tabIcons() {
    return this.visibleTabs.evaluateAll((tabs) =>
      tabs.map((tab) => tab.querySelector('svg')!.getBoundingClientRect().top),
    );
  }
  row(name: string) {
    return this.rows.filter({ has: this.page.getByRole('heading', { name, exact: true }) });
  }
  filter(label: string) {
    return this.filters.getByRole('button', { name: new RegExp('^' + label) });
  }
  chooseStatus(label: string) {
    return this.filter(label).click();
  }
  openMore() {
    return this.moreTab.click();
  }
  openByName(name: string) {
    return this.link(name).click();
  }
  submitByKeyboard() {
    return this.name.press('Enter');
  }
  edit(name: string) {
    return this.link('Edit ' + name)
      .last()
      .click();
  }
  actions(name: string) {
    return this.row(name).locator('.actions .btn');
  }
  /** The names of controls on the page shorter than 44 px. */
  smallTargets() {
    return this.main
      .locator('a, button, input')
      .evaluateAll((controls) =>
        controls
          .filter((item) => item.checkVisibility() && item.getBoundingClientRect().height < 43.9)
          .map((item) => item.textContent?.trim() || item.getAttribute('aria-label')),
      );
  }
  find(words: string) {
    return this.search.fill(words);
  }
  copyLink(name: string) {
    return this.button('Copy link to ' + name).click();
  }
  viewPage(name: string) {
    return this.page.getByRole('link', { name: `View page of ${name} (opens in a new tab)` });
  }
  act(action: string) {
    return this.button(action).click();
  }
  start() {
    return this.create.first().click();
  }
  enterName(name: string) {
    return this.name.fill(name);
  }
  submit() {
    return this.dialog.getByRole('button', { name: 'Create and edit' }).click();
  }
  clipboard() {
    return this.page.evaluate(() => navigator.clipboard.readText());
  }
  allowClipboard() {
    return this.page.context().grantPermissions(['clipboard-read', 'clipboard-write']);
  }
  expectEditor(id: string) {
    return expect(this.page).toHaveURL(new RegExp(`/collections/${id}$`));
  }
}
