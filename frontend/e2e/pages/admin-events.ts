import { expect, type Locator } from '@playwright/test';
import { AdminPage } from './admin';
import { QueryField } from './query-field';
import { PublishDialog } from './admin-publish';
import { HideSimilarDialog } from './admin-hide-similar';

type Filter = 'All' | 'Needs images' | 'Score review' | 'Drafts';

export class AdminEventsPage extends AdminPage {
  readonly publish = new PublishDialog(this.confirmation);
  readonly hiding = new HideSimilarDialog(this.page);
  readonly rows = this.main.getByRole('tabpanel').getByRole('listitem');
  /** The event rows alone: a row's tags are list items too. */
  readonly eventRows = this.rows.and(this.page.locator('[aria-posinset]'));
  readonly columns = this.main.locator('.columns');
  readonly searchBox = this.main.getByRole('searchbox', { name: 'Search events' });
  readonly activities = this.main.getByRole('searchbox', { name: 'Search activities' });
  readonly query = new QueryField(
    this.main,
    this.main.getByRole('textbox', { name: 'Event query' }),
  );
  readonly sort = this.main.getByRole('combobox', { name: 'Sort' });
  readonly field = this.main.getByRole('combobox', { name: 'Filter field' });
  /** Ask in plain words (L2-405). */
  readonly prompt = this.main.getByRole('textbox', { name: 'What are you looking for?' });
  readonly ask = this.main.getByRole('region', { name: 'Ask in plain words' });
  readonly suggestion = this.ask.locator('.suggestion code');
  /** The query Ask builds on, shown above the words (L2-405 criterion 8). */
  readonly starting = this.ask.locator('.start code');
  readonly copy = this.button('Copy query');
  /** Plain words become a query, written and shown under Ask. */
  async askFor(words: string) {
    await this.typeWords(words);
    await this.button('Write query').click();
  }
  /** Type plain words in Ask without writing a query. */
  typeWords(words: string) {
    return this.prompt.fill(words);
  }
  clipboard() {
    return this.page.evaluate(() => navigator.clipboard.readText());
  }
  allowClipboard() {
    return this.page.context().grantPermissions(['clipboard-read', 'clipboard-write']);
  }
  /** The browser refuses to write to the clipboard. Call before opening a page. */
  refuseClipboard() {
    return this.page.addInitScript(() =>
      Object.defineProperty(navigator, 'clipboard', {
        value: { writeText: () => Promise.reject(new DOMException('Denied', 'NotAllowedError')) },
      }),
    );
  }
  async copyByKeyboard() {
    await this.copy.focus();
    await this.copy.press('Enter');
  }
  readonly savedName = this.page.getByRole('textbox', { name: 'Name', exact: true });
  act(name: string) {
    return this.button(name).click();
  }
  toggleByKeyboard(name: string) {
    return this.button(name).press('Space');
  }
  fromAge(age: number) {
    return this.main.getByRole('combobox', { name: 'From age' }).selectOption(String(age));
  }
  raiseScore() {
    return this.main.getByRole('slider', { name: 'Lowest Oggio score' }).press('ArrowRight');
  }
  async addCondition(field: string, value: string) {
    await this.field.selectOption(field);
    await this.main.getByRole('textbox', { name: 'Filter value' }).fill(value);
    await this.act('Add filter');
  }
  orderBy(label: string) {
    return this.sort.selectOption({ label });
  }
  findActivity(words: string) {
    return this.activities.fill(words);
  }
  nameSearch(name: string) {
    return this.savedName.fill(name);
  }
  useSaved(name: string) {
    return this.main.getByRole('button', { name: 'Use ' + name + ' ' }).click();
  }
  async apply(text: string) {
    await this.query.write(text);
    await this.button('Apply').click();
  }
  /** The rows that stand in for events while they load. */
  readonly blanks = this.main.locator('.blank');
  readonly blankPicture = this.blanks.first().locator('.thumbnail');
  readonly heads = this.columns.locator('span');
  /** "{shown} of {all}" above the list (L2-403). */
  readonly shown = this.main.locator('.shown');
  readonly empty = this.heading('No events yet');
  readonly manage = this.page.getByRole('menuitem', { name: 'Manage images' });
  readonly feature = this.page.getByRole('menuitem', { name: /home page/ });
  readonly menu = this.page.getByRole('menu');

  override open() {
    return super.open('/events');
  }
  row(title: string) {
    return this.rows.filter({ has: this.text(title) });
  }
  cover(title: string) {
    return this.row(title).locator('img');
  }
  /** The event's title, as the row shows it. */
  name(title: string) {
    return this.row(title).locator('strong').first();
  }
  when(title: string, venue: string) {
    return this.row(title).getByText(venue);
  }
  /** The score, images and status of a row, from LG. */
  cells(title: string) {
    return this.row(title).locator('.wide').all();
  }
  /** Words under a score or a count, such as what is missing. */
  note(title: string, words: string) {
    return this.row(title).getByText(words).filter({ visible: true });
  }
  /** When a row's source last listed it, such as "Checked Dec 15" (L2-390). */
  checked(title: string, words: string) {
    return this.row(title).getByText(words);
  }
  noteIcon(title: string, words: string) {
    return this.note(title, words).locator('og-icon');
  }
  /** The drawing before each action of the open menu. */
  menuPictures() {
    return this.menu
      .locator('[role=menuitem] > og-icon:first-child svg')
      .evaluateAll((all) => all.map((svg) => svg.innerHTML));
  }
  menuIcons(action: Locator) {
    return action.locator('og-icon svg');
  }
  picture(title: string) {
    return this.row(title).locator('.thumbnail');
  }
  homeMarker(title: string) {
    return this.row(title).getByText('Home', { exact: true });
  }
  /** The wide column and compact summary both render the status; only one is shown. */
  publication(title: string, status: 'Published' | 'Draft') {
    return this.row(title).getByText(status, { exact: true }).filter({ visible: true });
  }
  actions(title: string) {
    return this.button('Actions for ' + title);
  }
  openMenu(title: string) {
    return this.actions(title).click();
  }
  /** Scroll down until a row titled `title` is in the page: only rows near the screen are (L2-403). */
  async reach(title: string) {
    const row = this.actions(title).first();
    await this.page.evaluate(() => scrollTo(0, 0));
    await expect(async () => {
      if (!(await row.count())) await this.page.evaluate(() => scrollBy(0, innerHeight / 2));
      expect(await row.count()).toBeGreaterThan(0);
    }).toPass();
    return row;
  }
  /** Open the menu of a row that may be further down the list. */
  async openMenuOf(title: string) {
    await (await this.reach(title)).click();
  }
  /** Open "Hide similar" from the first row titled `title` (L2-404). */
  async hideSimilar(title: string) {
    await (await this.reach(title)).click();
    await this.menu.getByRole('menuitem', { name: 'Hide similar' }).click();
    return this.hiding.for(title);
  }
  /** The same, with the keyboard alone. */
  async hideSimilarByKeyboard(title: string) {
    await (await this.reach(title)).focus();
    await this.page.keyboard.press('Enter');
    await this.menu.getByRole('menuitem', { name: 'Hide similar' }).focus();
    await this.page.keyboard.press('Enter');
    return this.hiding.for(title);
  }
  readonly menuItems = this.menu.getByRole('menuitem');
  /** Open the event of the first row titled `title`. */
  openEvent(title: string) {
    return this.row(title).first().getByRole('link').first().click();
  }
  expectAddress(address: RegExp) {
    return expect(this.page).toHaveURL(address);
  }
  pressEscape() {
    return this.page.keyboard.press('Escape');
  }
  /** Words anywhere in the page, such as a notice. */
  words(text: string | RegExp) {
    return this.page.getByText(text);
  }
  chip(name: string | RegExp) {
    return this.page.getByRole('button', { name });
  }
  removeChip(name: string | RegExp) {
    return this.chip(name).click();
  }
  tab(name: Filter) {
    return this.main.getByRole('tab', { name: new RegExp('^' + name + '\\b') });
  }

  search(query: string) {
    return this.searchBox.fill(query);
  }
  clear() {
    return this.button('Clear search and filters').click();
  }
  select(name: Filter) {
    return this.tab(name).click();
  }
  moveFrom(name: Filter, key: 'ArrowLeft' | 'ArrowRight' | 'Home' | 'End') {
    return this.tab(name).press(key);
  }
  retry() {
    return this.button('Try again').click();
  }
  refresh() {
    return this.button('Check again').click();
  }
  /** The row at a place in the list, counting from 1 (L2-403). */
  position(place: number) {
    return this.rows.and(this.page.locator(`[aria-posinset="${place}"]`));
  }
  /** The places of the rows in the page, in order. */
  positions() {
    return this.rows.evaluateAll((rows) => rows.map((row) => Number(row.ariaPosInSet)));
  }
  /** The height of the whole list, rows and the room kept for the rest. */
  listHeight() {
    return this.main.locator('ul.rows').evaluate((list) => list.getBoundingClientRect().height);
  }
  scrollToEnd() {
    return this.page.evaluate(() => scrollTo(0, document.documentElement.scrollHeight));
  }
  scrollBy(pixels: number) {
    return this.page.evaluate((by) => scrollBy(0, by), pixels);
  }
  /** The link that opens a row's event. */
  openLink(title: string) {
    return this.row(title)
      .getByRole('link', { name: new RegExp('^' + title + '\\b') })
      .first();
  }
  /** Tab to the next row's link, past the row's actions. */
  /** Each row has three stops at this width: the event, its actions and its tags (L2-406). */
  async nextRow() {
    for (let stop = 0; stop < 3; stop++) await this.page.keyboard.press('Tab');
  }
  async previousRow() {
    for (let stop = 0; stop < 3; stop++) await this.page.keyboard.press('Shift+Tab');
  }
  openFocused() {
    return this.page.keyboard.press('Enter');
  }
  /** The API calls the page makes from now on. */
  watchApi() {
    const calls: string[] = [];
    this.page.on('request', (request) => {
      if (new URL(request.url()).pathname.startsWith('/api/')) calls.push(request.url());
    });
    return calls;
  }
  scoreLink(title: string) {
    return this.row(title).locator('a.score');
  }
  /** The wide column and compact summary both carry the score; only one is shown. */
  scoreText(title: string, words: string) {
    return this.row(title).getByText(words, { exact: true }).filter({ visible: true });
  }
  scoreBadge(title: string) {
    return this.row(title).locator('og-score-badge').filter({ visible: true });
  }
  openScore(title: string) {
    return this.scoreLink(title).click();
  }
  scoreAction() {
    return this.page.getByRole('menuitem', { name: 'Score and override' }).click();
  }
  detailsAction() {
    return this.page.getByRole('menuitem', { name: 'Details' }).click();
  }
  openGallery(title: string) {
    return this.row(title).locator('a[href$="/images"]').click();
  }
  keyboardMenu(title: string, position: 'first' | 'last' = 'first') {
    return this.actions(title).press(position === 'first' ? 'ArrowDown' : 'ArrowUp');
  }
  menuKey(key: 'ArrowUp' | 'ArrowDown' | 'Enter' | 'Home' | 'End' | 'Escape') {
    return this.page.keyboard.press(key);
  }
  async review(title: string) {
    await this.actions(title).click();
    await this.feature.click();
  }
  /** Bring a row into view, and say how far the window is scrolled (L2-402). */
  async scrollTo(title: string) {
    await this.row(title).scrollIntoViewIfNeeded();
    return this.scrolled();
  }
  scrolled() {
    return this.page.evaluate(() => window.scrollY);
  }
  /** The browser's own Back button. */
  back() {
    return this.page.goBack();
  }
  viewLive() {
    return this.button('View').click();
  }
}
