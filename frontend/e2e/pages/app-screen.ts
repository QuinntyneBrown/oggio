import type { Page } from '@playwright/test';
import { Screen } from './screen';

/** The tab bar on phones that becomes a sidebar from 768 px. */
export class PrimaryNav {
  constructor(readonly page: Page) {}

  get root() {
    return this.page.getByRole('navigation', { name: 'Primary' });
  }
  get tabs() {
    return this.root.getByRole('link');
  }
  tab(name: 'Today' | 'Ahead' | 'Plans' | 'Household') {
    return this.root.getByRole('link', { name, exact: true });
  }
  /** The sidebar that holds the tabs from 768 px. */
  get rail() {
    return this.page.getByRole('complementary');
  }
  get brand() {
    return this.page.getByRole('link', { name: 'Oggio', exact: true });
  }
  get skipLink() {
    return this.page.getByRole('link', { name: 'Skip to content', exact: true });
  }
  get content() {
    return this.page.locator('#content');
  }
}

/** A screen in the finished app, opened from the primary navigation or its own path. */
export abstract class AppScreen extends Screen {
  abstract readonly path: string;
  readonly nav: PrimaryNav;

  constructor(page: Page) {
    super(page);
    this.nav = new PrimaryNav(page);
  }

  open() {
    return this.page.goto(this.path);
  }
}
