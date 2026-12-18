import type { Locator } from '@playwright/test';
import { AdminPage } from './admin';
import { TagField } from './admin-tag-field';
import { TagFilterGroup } from './admin-tag-filter';

/** Oggio Admin › Tags: find events, restaurants and films by tag (L2-395). */
export class AdminTagsPage extends AdminPage {
  readonly navLink = this.sidebar.getByRole('link', { name: 'Tags', exact: true });
  readonly facts = this.main.locator('.page-heading p');
  readonly find = new TagFilterGroup(this.page.locator('og-tag-filter').first());
  readonly expression = this.main.locator('.expression');
  readonly count = this.main.locator('.count');
  readonly results = this.main.locator('ul.results > li');
  readonly search = this.main.getByRole('searchbox', { name: 'Search titles and tags' });
  readonly query = this.main.getByRole('textbox', { name: 'Tag query' });
  readonly problem = this.main.locator('.query og-query-field [role="alert"]');
  readonly empty = this.main.locator('.empty h2');
  readonly loading = this.main.getByText('Loading tags');
  readonly field = new TagField(this.main.locator('og-tag-input').first());

  /** On a phone, Tags is under More. */
  readonly more = this.page.locator('og-more-tab summary');
  readonly moreLink = this.page.locator('og-more-tab').getByRole('link', { name: 'Tags' });
  openMore() {
    return this.more.click();
  }
  followMore() {
    return this.moreLink.click();
  }
  override open(search = '') {
    return super.open('/tags' + search);
  }
  address() {
    return decodeURIComponent(new URL(this.page.url()).search);
  }
  result(title: string) {
    return this.results.filter({ hasText: title });
  }
  kindOf(row: Locator) {
    return row.locator('.kind');
  }
  titleLink(title: string) {
    return this.main.getByRole('link', { name: title });
  }
  marked(row: Locator) {
    return row.locator('.tag--marked');
  }
  kind(name: 'Events' | 'Restaurants' | 'Films') {
    return this.main.getByRole('button', { name: new RegExp('^' + name) });
  }
  toggle(name: 'Events' | 'Restaurants' | 'Films') {
    return this.kind(name).click();
  }
  searchFor(words: string) {
    return this.search.fill(words);
  }
  act(name: string) {
    return this.main.getByRole('button', { name, exact: true }).click();
  }
  /** The words of the query that are coloured as one kind, such as `field` or `keyword`. */
  coloured(kind: string) {
    return this.main.locator(`[data-testid="query-field"] [data-kind="${kind}"]`);
  }
  ask(text: string) {
    return this.query.fill(text);
  }
  editTags(title: string) {
    return this.main.getByRole('button', { name: 'Edit tags of ' + title, exact: true }).click();
  }
  editButton(title: string) {
    return this.main.getByRole('button', { name: 'Edit tags of ' + title, exact: true });
  }
}
