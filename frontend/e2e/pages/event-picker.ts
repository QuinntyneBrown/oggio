import { AdminPage } from './admin';

export class EventPickerPage extends AdminPage {
  async noOverflow() {
    const clipped = await this.dialog
      .locator('.dialog__body, .dialog__footer, .workbench, .results')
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
  readonly dialog = this.page.getByRole('dialog');
  readonly tray = this.dialog.getByRole('region', { name: 'Selection' });
  readonly filterField = this.dialog.getByRole('combobox', { name: 'Filter field', exact: true });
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
  private async aside(name: string) {
    const field = this.dialog.getByLabel(name, { exact: true });
    if (!(await field.isVisible()))
      await this.dialog.getByText('Filter events', { exact: true }).click();
    return field;
  }
  async between(from: string, to: string) {
    await (await this.aside('From')).fill(from);
    await (await this.aside('To')).fill(to);
  }
  async near(code: string) {
    await (await this.aside('Within an hour’s drive of')).fill(code);
    await this.act('Show within an hour');
  }
  sort(order: string) {
    return this.dialog.getByRole('combobox', { name: 'Sort', exact: true }).selectOption(order);
  }
  async run(query: string) {
    await this.query.fill(query);
    await this.act('Apply query');
  }
  readonly searchName = this.dialog.getByRole('textbox', { name: 'Search name' });
  nameSearch(name: string) {
    return this.searchName.fill(name);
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
