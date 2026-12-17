import { expect } from '@playwright/test';
import { AdminPage } from './admin';

/** A saved draft as families would see it, at `/collections/:id/preview`. */
export class AdminDraftPage extends AdminPage {
  readonly banner = this.page.getByRole('complementary', { name: 'Preview' });
  readonly back = this.banner.getByRole('link', { name: 'Back to the editor' });
  readonly name = this.page.locator('h1');
  readonly hero = this.page.locator('og-collection-hero');
  readonly picture = this.hero.getByRole('img');
  readonly getPicks = this.page.getByRole('link', { name: 'Get your picks' });
  readonly share = this.main.getByRole('button', { name: 'Share' });
  readonly pick = this.main.getByRole('region', { name: 'Toddler soft play' });
  readonly sections = this.main.locator('.sections h2');
  readonly cards = this.main
    .getByRole('region', { name: 'Everything in this collection' })
    .getByRole('listitem');
  /** The first card's way to its event. */
  readonly seeEvent = this.cards.first().getByRole('link').first();
  readonly menu = this.page.getByRole('navigation');
  readonly told = this.page.getByRole('status').filter({ hasText: 'The link works' });

  readonly signUp = this.main.getByRole('button', { name: 'Sign up' });
  readonly early = this.page.getByRole('status').filter({ hasText: 'Signing up works' });

  openAt(id = '00000000-0000-4000-8000-000000000002') {
    return this.open('/collections/' + id + '/preview');
  }
  pressShare() {
    return this.share.press('Enter');
  }
  pressSignUp() {
    return this.signUp.press('Enter');
  }
  goBack() {
    return this.back.press('Enter');
  }
  tryAgain() {
    return this.button('Try again').click();
  }
  async isAt(path: string) {
    await expect.poll(() => new URL(this.page.url()).pathname).toBe(path);
  }
  async isCalled(title: string) {
    await expect(this.page).toHaveTitle(title);
  }
  smallTargets() {
    return this.banner
      .locator('a')
      .evaluateAll((links) =>
        links
          .filter((link) => link.getBoundingClientRect().height < 43.9)
          .map((x) => x.textContent),
      );
  }
}
