import type { Locator } from '@playwright/test';
import { AdminPage } from './admin';

/** Text that is exactly this tag. */
const exactly = (tag: string) => new RegExp(`^${tag.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}$`);

/** One "Tags" field (L2-393). */
export class TagField {
  readonly label: Locator;
  readonly box: Locator;
  readonly list: Locator;
  readonly options: Locator;
  readonly chips: Locator;
  readonly hint: Locator;
  readonly problem: Locator;
  readonly said: Locator;
  readonly count: Locator;
  constructor(readonly root: Locator) {
    this.label = root.locator('label');
    this.box = root.getByRole('combobox');
    this.list = root.getByRole('listbox', { name: 'Tags in use' });
    this.options = root.getByRole('option');
    this.chips = root.locator('.tagfield__box > .tag');
    this.hint = root.locator('.tagfield__foot small').first();
    this.problem = root.getByRole('alert');
    this.said = root.getByRole('status');
    this.count = root.locator('.tagfield__count');
  }
  /** A tag's chip in the field (L2-400). */
  chip(tag: string) {
    return this.chips.filter({ hasText: exactly(tag) });
  }
  /** A suggestion's chip in the list. */
  option(tag: string) {
    return this.options.locator('.tag').filter({ hasText: exactly(tag) });
  }
  type(words: string) {
    return this.box.fill(words);
  }
  key(name: string) {
    return this.box.press(name);
  }
  choose(name: string | RegExp) {
    return this.root.getByRole('option', { name }).click();
  }
  remover(tag: string) {
    return this.root.getByRole('button', { name: 'Remove ' + tag, exact: true });
  }
  remove(tag: string) {
    return this.remover(tag).click();
  }
  focusRemover(tag: string) {
    return this.remover(tag).focus();
  }
}

/** The Tags field where staff edit one event, restaurant or film (L2-393). */
export class AdminTagFieldPage extends AdminPage {
  readonly fields = this.page.locator('og-tag-input');
  readonly tags = new TagField(this.fields.first());
  readonly name = this.page.getByRole('textbox', { name: 'Name' });

  /** A film on Film feed, with its tags and its field once "Edit tags" is chosen. */
  film(title: string) {
    const row = this.page.getByRole('listitem').filter({ hasText: title });
    return {
      shown: row.locator('og-tag-list'),
      tags: new TagField(row.locator('og-tag-input')),
      field: row.locator('og-tag-input'),
      edit: () => row.getByRole('button', { name: /^(Edit|Add) tags for / }).click(),
      done: () => row.getByRole('button', { name: 'Done' }).click(),
    };
  }
}
