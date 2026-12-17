import type { Route } from '@playwright/test';
import { AppScreen } from './app-screen';
import { collectionSlug } from '../fixtures/collection';

/** The signup box on a collection's page (L2-335). */
export class CollectionSignup extends AppScreen {
  readonly path = '/c/' + collectionSlug;
  readonly getUpdates = this.main.getByRole('button', { name: 'Get updates' });
  readonly box = this.page.locator('og-signup-box section');
  readonly name = this.box.getByRole('heading', { level: 2 });
  readonly words = this.box.locator('.copy p');
  readonly field = this.box.getByRole('textbox', { name: 'Email' });
  readonly send = this.box.getByRole('button');
  readonly problem = this.box.getByRole('alert');
  readonly small = this.box.locator('.small');
  readonly notice = this.box.getByRole('link', { name: /^See our privacy notice\./ });
  readonly done = this.box.locator('.done p');
  readonly sent: unknown[] = [];

  /** Answers each signup, and keeps what was asked. */
  serve(answer: number | ((route: Route) => unknown) = 202) {
    return this.page.route('**/api/collections/*/signups', (route) => {
      this.sent.push(route.request().postDataJSON());
      return typeof answer === 'number'
        ? route.fulfill({ status: answer, body: '' })
        : answer(route);
    });
  }
  async signUp(email: string) {
    await this.field.fill(email);
    await this.send.click();
  }
}

/** The page a confirmation email links to. */
export class ConfirmPage extends AppScreen {
  readonly path = `/c/${collectionSlug}/confirm?t=signed.link`;
  readonly confirm = this.main.getByRole('button', { name: /^Confirm/ });
  readonly lead = this.main.locator('.welcome__lead');
  readonly see = this.main.getByRole('link', { name: 'See the collection' });
  readonly asked: string[] = [];

  /** `details` is what opening the link says, and `outcome` what "Confirm" does. A number is a failure. */
  serve(details: object | number, outcome?: object | number | ((route: Route) => unknown)) {
    return this.page.route(`**/api/collections/${collectionSlug}/confirm?*`, (route) => {
      const { searchParams } = new URL(route.request().url());
      const method = route.request().method();
      this.asked.push(`${method} ${searchParams.get('t')}`);
      const answer = method === 'GET' ? details : outcome;
      if (typeof answer === 'function') return (answer as (route: Route) => unknown)(route);
      return typeof answer === 'number'
        ? route.fulfill({ status: answer, body: '' })
        : route.fulfill({ json: answer });
    });
  }
}
