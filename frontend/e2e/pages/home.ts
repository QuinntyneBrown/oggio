import type { Page } from '@playwright/test';
export class Home {
  constructor(readonly page: Page) {}
  open() {
    return this.page.goto('/');
  }
  get brand() {
    return this.page.getByText('Oggio', { exact: true });
  }
}
