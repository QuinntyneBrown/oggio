import type { Locator } from '@playwright/test';

/** A query in code type, coloured by its parts, with suggestions for the word at the caret. */
export class QueryField {
  readonly frame: Locator;
  readonly list: Locator;
  readonly options: Locator;
  readonly active: Locator;
  readonly clear: Locator;
  readonly run: Locator;
  constructor(
    root: Locator,
    readonly input: Locator,
  ) {
    this.frame = root.getByTestId('query-field');
    this.list = root.getByRole('listbox', { name: 'Suggestions' });
    this.options = this.list.getByRole('option');
    this.active = this.list.getByRole('option', { selected: true });
    this.clear = root.getByRole('button', { name: 'Clear query' });
    this.run = root.getByRole('button', { name: 'Apply', exact: true });
  }
  option(name: string) {
    // A field's hint is part of its name.
    return this.options.filter({ has: this.list.page().getByText(name, { exact: true }) });
  }
  /** The words drawn as one part of the language: field, op, value, keyword or error. */
  words(kind: string) {
    return this.frame.locator(`[data-kind=${kind}]`);
  }
  /** The colour of the first such word, as `#rrggbb`. */
  colour(kind: string) {
    return this.words(kind)
      .first()
      .evaluate(
        (word) =>
          '#' +
          getComputedStyle(word)
            .color.match(/\d+/g)!
            .slice(0, 3)
            .map((part) => Number(part).toString(16).padStart(2, '0'))
            .join(''),
      );
  }
  write(text: string) {
    return this.input.fill(text);
  }
  /** Write a query and run it with Apply. */
  async apply(text: string) {
    await this.input.fill(text);
    await this.run.click();
  }
  key(key: string) {
    return this.input.press(key);
  }
  /** Type as a person does, so the list follows each letter. */
  type(text: string) {
    return this.input.pressSequentially(text);
  }
  async choose(name: string) {
    await this.option(name).click();
  }
  /** The text that is selected in the field. */
  selected() {
    return this.input.evaluate((field) => {
      const { value, selectionStart, selectionEnd } = field as HTMLTextAreaElement;
      return value.slice(selectionStart, selectionEnd);
    });
  }
  /** How far the coloured words sit from the text that is being edited. */
  drift() {
    return this.frame.evaluate((frame) => {
      const ink = frame.querySelector('.ink')!;
      const text = frame.querySelector('textarea')!;
      const [a, b] = [ink.getBoundingClientRect(), text.getBoundingClientRect()];
      const [x, y] = [getComputedStyle(ink), getComputedStyle(text)];
      return {
        box: [a.x - b.x, a.y - b.y, a.width - b.width, a.height - b.height].map(Math.round),
        type: (
          ['fontFamily', 'fontSize', 'lineHeight', 'padding', 'letterSpacing'] as const
        ).filter((key) => x[key] !== y[key]),
        hidden: text.scrollHeight - text.clientHeight,
      };
    });
  }
}
