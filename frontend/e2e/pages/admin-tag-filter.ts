import type { Locator } from '@playwright/test';
import { AdminPage } from './admin';

/** Text that is exactly this tag. */
const exactly = (tag: string) => new RegExp(`^${tag.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}$`);

/** The "Tags" group that narrows a list (L2-394). */
export class TagFilterGroup {
  readonly inUse: Locator;
  readonly chosen: Locator;
  readonly match: Locator;
  readonly finder: Locator;
  readonly none: Locator;
  constructor(readonly root: Locator) {
    this.inUse = root.locator('.tagfilter__name');
    this.chosen = root.getByRole('list', { name: 'Chosen tags' }).getByRole('listitem');
    this.match = root.getByRole('radiogroup', { name: 'Match' });
    this.finder = root.getByRole('searchbox', { name: 'Find a tag' });
    this.none = root.getByText('No tags match');
  }
  /** A tag's chip among the tags in use. */
  chip(tag: string) {
    return this.inUse.locator('.tag').filter({ hasText: exactly(tag) });
  }
  /** A chosen tag's chip, must-have or left out. */
  chosenChip(tag: string) {
    return this.chosen.locator('.tag').filter({ hasText: exactly(tag) });
  }
  need(tag: string) {
    return this.root.getByRole('button', { name: 'Must have ' + tag, exact: true }).click();
  }
  leaveOut(tag: string) {
    return this.root.getByRole('button', { name: 'Leave out ' + tag, exact: true }).click();
  }
  remove(tag: string) {
    return this.root.getByRole('button', { name: 'Remove ' + tag, exact: true }).click();
  }
  /** The Tags page says "All of them · AND" and "Any of them · OR". */
  way(name: string) {
    return this.match.getByRole('radio', { name, exact: true });
  }
  choose(name: string) {
    return this.way(name).click();
  }
  find(words: string) {
    return this.finder.fill(words);
  }
  showAll() {
    return this.root.getByRole('button', { name: /^Show all \d+$/ }).click();
  }
  clear() {
    return this.root.getByRole('button', { name: 'Clear tags' }).click();
  }
}

/** A list in Oggio Admin that tags narrow: Events, Restaurants and the films of Film feed (L2-394). */
export class AdminTagFilterPage extends AdminPage {
  readonly tags = new TagFilterGroup(this.page.locator('og-tag-filter').first());
  readonly events = this.main.getByRole('tabpanel').locator('ul > li');
  readonly restaurants = this.main.locator('og-load-state > ul > li');
  readonly films = this.page.locator('ul[aria-labelledby="coming"] > li');
  readonly filmCount = this.page.getByTestId('film-count');
  readonly query = this.page.getByRole('textbox', { name: 'Event query' });
  readonly said = this.main.getByRole('status');
  readonly noEvents = this.heading('No events match this filter');
  address() {
    return decodeURIComponent(new URL(this.page.url()).search);
  }
  /** The tags a row shows, with the names "+{n}" stands for. */
  shown(row: Locator) {
    return row.locator('og-tag-list');
  }
  /** One tag's chip on a row, in its colour (L2-400). */
  chip(row: Locator, tag: string) {
    return row.locator('og-tag-list .tag').filter({ hasText: exactly(tag) });
  }
  more(row: Locator) {
    return row.locator('og-tag-list .tags__more');
  }
  showFilters() {
    return this.page.getByRole('button', { name: 'Filters', exact: true }).click();
  }
  showQuery() {
    return this.page.getByRole('button', { name: 'Query', exact: true }).click();
  }
  clearFilters() {
    return this.main.getByRole('button', { name: 'Clear filters', exact: true }).click();
  }
}
