import type { Locator } from '@playwright/test';
import { AdminPage } from './admin';
import { QueryField } from './query-field';

export class EventPickerPage extends AdminPage {
  async noOverflow() {
    const clipped = await this.dialog
      .locator('.dialog__header, .dialog__body, .dialog__footer, .bench, .results')
      .evaluateAll((nodes) =>
        nodes.filter((n) => n.scrollWidth > n.clientWidth + 1).map((n) => n.className),
      );
    if (clipped.length) throw new Error('Clipped: ' + clipped.join(', '));
  }
  keyboard(action: string) {
    return this.action(action).press('Enter');
  }
  async capture(name: string) {
    if (!process.env['PICKER_REVIEW']) return;
    await this.page.screenshot({
      path: process.env['PICKER_REVIEW'] + '/' + name + '.jpg',
      type: 'jpeg',
      quality: 86,
      animations: 'disabled',
    });
  }
  readonly leaked: string[] = [];
  async model(response: string) {
    this.page.on('request', (request) => {
      if (
        decodeURIComponent(request.url()).includes('skating') ||
        request.postData()?.includes('skating')
      )
        this.leaked.push(request.url());
    });
    await this.page.addInitScript((text) => {
      Object.defineProperty(window, 'LanguageModel', {
        configurable: true,
        value:
          text === 'unavailable'
            ? undefined
            : {
                availability: async () => (text === 'download' ? 'downloadable' : 'available'),
                create: async (options: {
                  monitor: (target: EventTarget) => void;
                  signal: AbortSignal;
                }) => {
                  if (text === 'download') {
                    const target = new EventTarget();
                    options.monitor(target);
                    target.dispatchEvent(
                      Object.assign(new Event('downloadprogress'), { loaded: 0.42 }),
                    );
                    await new Promise((_, reject) =>
                      options.signal.addEventListener('abort', () => reject(options.signal.reason)),
                    );
                  }
                  if (text === 'declined') throw new DOMException('Blocked', 'NotAllowedError');
                  return {
                    destroy: () => undefined,
                    prompt: async (
                      _prompt: string,
                      { responseConstraint }: { responseConstraint: { required: string[] } },
                    ) => {
                      if (!responseConstraint?.required.includes('query'))
                        throw new Error('Expected a query schema');
                      if (text === 'late') await new Promise((resolve) => setTimeout(resolve, 300));
                      if (text === 'malformed') return 'not JSON';
                      return JSON.stringify({ query: text === 'late' ? 'price = null' : text });
                    },
                  };
                },
              },
      });
    }, response);
  }
  async ask() {
    await this.act('Ask');
    await this.dialog
      .getByRole('textbox', { name: 'Ask on this device' })
      .fill(
        'Find free swimming or skating for the sample family today after 4 pm, within a 30-minute drive, earliest first.',
      );
    await this.act('Suggest query');
  }
  /** The picker itself. Saving a search opens a small dialog inside it. */
  readonly dialog = this.page.getByRole('dialog').first();
  readonly tray = this.dialog.getByRole('region', { name: 'Selection' });
  readonly filterField = this.dialog.getByRole('combobox', { name: 'Filter field', exact: true });
  readonly query = this.dialog.getByRole('textbox', { name: 'Event query' });
  readonly field = new QueryField(this.dialog, this.query);
  readonly results = this.dialog.getByRole('list', { name: 'Event results' }).getByRole('listitem');
  async filter(key: string, op: string, value: string) {
    const field = this.dialog.getByRole('combobox', { name: 'Filter field', exact: true });
    await this.showFilters(field);
    await field.selectOption(key);
    await this.dialog.getByRole('combobox', { name: 'Comparison', exact: true }).selectOption(op);
    await this.dialog.getByLabel('Filter value', { exact: true }).fill(value);
    await this.act('Add filter');
    await this.hideFilters();
  }
  private async aside(name: string) {
    const field = this.dialog.getByLabel(name, { exact: true });
    await this.showFilters(field);
    return field;
  }
  readonly panel = this.dialog.locator('.dialog__panel').first();
  readonly rail = this.dialog.getByRole('complementary', { name: 'Filters' });
  readonly columns = this.dialog.locator('.columns');
  readonly chips = this.dialog.locator('.chips').getByRole('button', { name: /^Remove / });
  readonly saved = this.dialog.getByRole('region', { name: 'Saved searches' });
  readonly prompt = this.dialog.getByRole('textbox', { name: 'Ask on this device' });
  /** How often the catalogue has been asked for since this was called. */
  countSearches() {
    let count = 0;
    this.page.on('request', (request) => {
      if (new URL(request.url()).pathname.endsWith('/carousels/events')) count++;
    });
    return () => count;
  }
  /** One fact of the first result. */
  cell(text: string) {
    return this.results
      .first()
      .locator('strong, .place, .cell')
      .filter({ hasText: new RegExp('^\\s*' + text + '\\s*$') });
  }
  choice(name: string) {
    return this.rail.locator('label').filter({ hasText: name });
  }
  tick(name: string) {
    return this.choice(name).getByRole('checkbox').check();
  }
  look(field: string, words: string) {
    return this.rail.getByRole('textbox', { name: field }).fill(words);
  }
  slide(name: string, value: number) {
    return this.rail.getByRole('slider', { name }).fill(`${value}`);
  }
  async ages(from: string, to: string) {
    await this.rail.getByRole('combobox', { name: 'From age' }).selectOption(from);
    await this.rail.getByRole('combobox', { name: 'To age' }).selectOption(to);
  }
  /** With the keyboard, as focus has to follow. */
  openFilters() {
    return this.filterButton.press('Enter');
  }
  readonly filterButton = this.dialog.getByRole('button', { name: /^Filter events/ });
  /** Below LG the filters cover the results until this is used. */
  private async hideFilters() {
    const back = this.dialog.getByRole('button', { name: /^Show \d+ events?$/ });
    if (!(await back.isVisible())) return;
    await back.click();
    await back.waitFor({ state: 'hidden' });
  }
  private async showFilters(field: Locator) {
    if (!(await field.isVisible())) await this.filterButton.click();
  }
  async between(from: string, to: string) {
    await (await this.aside('From')).fill(from);
    await (await this.aside('To')).fill(to);
    await this.hideFilters();
  }
  async near(code: string) {
    await (await this.aside('Within an hour’s drive of')).fill(code);
    await this.act('Show within an hour');
    await this.hideFilters();
  }
  sort(order: string) {
    return this.dialog.getByRole('combobox', { name: 'Sort', exact: true }).selectOption(order);
  }
  async run(query: string) {
    await this.query.fill(query);
    await this.act('Apply');
  }
  readonly searchName = this.dialog.getByRole('textbox', { name: 'Name', exact: true });
  nameSearch(name: string) {
    return this.searchName.fill(name);
  }
  start() {
    return this.button('Open picker').click();
  }
  discard() {
    return this.button('Discard').click();
  }
  /** Run a saved search. Its button also reads out the query. */
  use(name: string) {
    return this.dialog.getByRole('button', { name: new RegExp('^Use ' + name) }).click();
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
