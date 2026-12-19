import { AdminPage } from './admin';
import { expect } from '@playwright/test';

export class AdminCarouselsPage extends AdminPage {
  readonly name = this.page.getByRole('textbox', { name: /^Title/ });
  readonly note = this.page.getByRole('textbox', { name: /^Note/ });
  readonly preview = this.page.getByRole('region', { name: 'As families see it' });
  readonly create = this.link('New carousel');
  readonly add = this.button('Add events');
  readonly picker = this.page.getByRole('dialog', { name: 'Choose carousel events' });
  readonly options = this.picker.getByRole('checkbox');
  readonly rows = this.main.getByRole('listitem');
  readonly picks = this.main.getByRole('list', { name: 'Selected events' }).getByRole('listitem');
  readonly selectedTitles = this.picks.locator('strong');
  readonly summary = this.main.getByRole('alert').filter({ hasText: /Check \d+ things?\./ });
  readonly search = this.picker.getByRole('searchbox');
  openProblem(message: string) {
    return this.summary.getByRole('link', { name: message }).click();
  }

  readonly dialog = this.page.getByRole('alertdialog');
  readonly stage = this.main.locator('.page-heading .chip');
  readonly titles = this.main.getByRole('listitem').locator('strong');

  readonly suggestOffers = this.button('Suggest carousels');
  readonly suggest = this.suggestOffers.first();
  readonly statuses = this.main.getByRole('status');
  readonly alerts = this.main.getByRole('alert');
  readonly firstRow = this.rows.first();
  readonly reading = this.button('Reading 9 upcoming events…');
  readonly suggestions = this.main.getByRole('list', { name: 'Suggestions' }).getByRole('listitem');
  readonly firstSuggestion = this.suggestions.first();
  readonly waiting = this.main.locator('.waiting');
  readonly unavailable = this.main
    .getByRole('status')
    .filter({ hasText: 'Suggestions aren’t available right now. Everything else works.' });
  readonly subtitle = this.main.locator('.page-heading p');
  readonly kind = this.main.locator('.kind');
  readonly saved = this.main.locator('.state');
  /** The buttons under the form, in order. */
  readonly actions = this.main.locator('.publishing').getByRole('button');
  readonly why = this.main.locator('.why');
  readonly history = this.main.getByRole('region', { name: 'History' }).getByRole('listitem');

  readonly suggested = this.picker.getByRole('region', { name: /^Suggested for/ });
  readonly suggestedOptions = this.suggested.getByRole('checkbox');
  readonly fill = this.button('Fill with suggestions');
  readonly topUps = this.main.getByRole('region', { name: /could fit$/ });
  readonly tryAgain = this.page.getByRole('button', { name: 'Try again' });
  // The Source, Combine and Order of a carousel from collections.
  readonly source = this.main.getByRole('region', { name: 'Source' });
  readonly sourceRows = this.source.getByRole('listitem');
  readonly sourceLinks = this.sourceRows.getByRole('link');
  readonly sourceMoves = this.source.getByRole('button', { name: /^Move/ });
  readonly limit = this.main.getByRole('slider', { name: 'Show up to' });
  readonly order = this.main.getByRole('region', { name: /^Order/ });
  readonly orderRows = this.order.getByRole('listitem');
  readonly kinds = this.main.getByRole('radiogroup', { name: 'Kind' }).getByRole('radio');
  // The Tags, Match and Show of a carousel from tags or from a query (L2-412, L2-413).
  readonly tagSource = this.main.getByRole('region', { name: /^Tags/ });
  readonly chosenTags = this.tagSource
    .getByRole('list', { name: 'Chosen tags' })
    .getByRole('listitem');
  readonly addTag = this.main.getByRole('searchbox', { name: 'Add a tag' });
  readonly offers = this.tagSource.getByRole('button', { name: /^Add / });
  readonly match = this.main.getByRole('radiogroup', { name: 'Match' });
  readonly query = this.main.getByRole('textbox', { name: 'Query', exact: true });
  readonly queryAlert = this.main.locator('og-query-field').getByRole('alert');
  readonly previewCards = this.preview.getByRole('listitem');
  offer(tag: string) {
    // Each offer is named "Add {tag} {n} items".
    const name = new RegExp('^Add ' + tag.replace(/[.*+?^${}()|[\]\\]/g, '\\$&') + ' \\d');
    return this.tagSource.getByRole('button', { name });
  }
  addTagNamed(tag: string) {
    return this.offer(tag).click();
  }
  findTag(words: string) {
    return this.addTag.fill(words);
  }
  show(name: string, on: boolean) {
    return this.showBox(name).setChecked(on);
  }
  writeQuery(query: string) {
    return this.query.fill(query);
  }
  removeTag(tag: string) {
    return this.button('Remove ' + tag).click();
  }
  showBox(name: string) {
    return this.main.getByRole('group', { name: 'Show' }).getByRole('checkbox', { name });
  }
  useBox(name: string) {
    return this.source.getByRole('checkbox', { name: 'Use ' + name });
  }
  use(...names: string[]) {
    return names.reduce<Promise<void>>(
      (before, name) => before.then(() => this.useBox(name).check()),
      Promise.resolve(),
    );
  }
  leaveOut(name: string) {
    return this.useBox(name).uncheck();
  }
  moveSource(name: string, way: 'up' | 'down') {
    return this.source.getByRole('button', { name: `Move ${way}: ${name}` }).click();
  }
  showUpTo(count: number) {
    return this.limit.fill(`${count}`);
  }
  openSource(name: string) {
    return this.source.getByRole('link', { name }).click();
  }

  topUp(name: string) {
    return this.main.getByRole('radio', { name });
  }
  chooseTopUp(name: string) {
    return this.topUp(name).check();
  }
  askAgain() {
    return this.tryAgain.click();
  }
  fillWithSuggestions() {
    return this.fill.click();
  }
  addSuggested(title: string) {
    return this.topUps.getByRole('button', { name: 'Add ' + title }).click();
  }
  skipSuggested(title: string) {
    return this.topUps.getByRole('button', { name: 'Skip ' + title }).click();
  }
  addAll() {
    return this.topUps.getByRole('button', { name: 'Add all' }).click();
  }
  pickRow(title: string) {
    return this.picks.filter({ hasText: title });
  }
  tab(name: string) {
    return this.page.getByRole('tab', { name: new RegExp('^' + name) });
  }
  /** A radio whose name starts with these words. A hint may follow them. */
  option(name: string) {
    return this.page.getByRole('radio', { name: new RegExp('^' + name) });
  }
  reviewWaiting() {
    return this.waiting.getByRole('button', { name: 'Review' }).click();
  }
  back() {
    return this.main.getByRole('link', { name: 'Carousels', exact: true }).click();
  }
  /** Take over the page's timers, so a minute can pass without waiting for it. */
  holdClock() {
    return this.page.clock.install();
  }
  pass(milliseconds: number) {
    return this.page.clock.fastForward(milliseconds);
  }
  async focusReview(title: string) {
    await this.link('Review ' + title).focus();
  }
  ask() {
    return this.suggest.click();
  }
  tabOn() {
    return this.page.keyboard.press('Tab');
  }
  enter() {
    return this.page.keyboard.press('Enter');
  }
  /** How far the page itself scrolls sideways. */
  sidewaysScroll() {
    return this.page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
    );
  }
  suggestionCard(title: string) {
    return this.suggestions.filter({ has: this.page.getByRole('heading', { name: title }) });
  }
  review(title: string) {
    return this.link('Review ' + title).click();
  }
  dismiss(title: string) {
    return this.button('Dismiss ' + title).click();
  }
  reason(event: string) {
    return this.picks.filter({ hasText: event }).locator('.reason');
  }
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
  async apply(count: number) {
    await expect(
      this.picker
        .getByRole('region', { name: 'Selection' })
        .getByRole('button', { name: /^Remove / }),
    ).toHaveCount(count);
    await this.button('Use these events').click();
  }
}
