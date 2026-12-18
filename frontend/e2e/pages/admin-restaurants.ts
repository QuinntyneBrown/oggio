import type { Locator } from '@playwright/test';
import { AdminPage } from './admin';

/** Oggio Admin › Restaurants (L2-387). */
export class AdminRestaurantsPage extends AdminPage {
  readonly facts = this.page.locator('.page-heading p');
  readonly rows = this.page.getByRole('listitem');
  readonly search = this.page.getByRole('searchbox', { name: 'Find a restaurant' });
  readonly noneYet = this.page.getByRole('heading', { name: 'No restaurants yet' });
  readonly ask = this.page.getByRole('alertdialog');

  row(name: string) {
    return this.rows.filter({ hasText: name });
  }
  show(label: string) {
    return this.page.getByRole('button', { name: new RegExp('^' + label) }).click();
  }
  find(words: string) {
    return this.search.fill(words);
  }
  act(row: string, action: string): Promise<void> {
    return this.row(row).getByRole('button', { name: action }).click();
  }
  answer(name: string) {
    return this.page.getByRole('button', { name }).click();
  }
  asking(name: string): Locator {
    return this.page.getByRole('alertdialog', { name });
  }
}
