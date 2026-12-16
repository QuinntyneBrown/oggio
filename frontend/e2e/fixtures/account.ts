import type { Account } from '@oggio/api';
import type { Page, Route } from '@playwright/test';

export const maya: Account = {
  name: 'Maya Rossi',
  email: 'maya.rossi@gmail.com',
  pictureUrl: null,
  createdAt: '2026-06-02T12:00:00Z',
};

/**
 * A browser the server has signed in: the hint it sets with the session, and the account the
 * session belongs to. `answer` replaces the account read, for a failing or an ended session.
 */
export async function signedIn(page: Page, account = maya, answer?: (route: Route) => unknown) {
  // The server sets the hint once, with the session. It holds no secret.
  await page.addInitScript(() => {
    if (sessionStorage.getItem('test.signed-in')) return;
    sessionStorage.setItem('test.signed-in', '1');
    document.cookie = '__Host-oggio-account=1; Path=/; Secure; SameSite=Lax';
  });
  // Email is not delivered unless a test says so, so My Account offers no choices.
  await page.route('**/api/account/preferences', (route) =>
    route.fulfill({
      json: { emailPick: false, emailTime: '07:00', weeklyLookAhead: false },
    }),
  );
  await page.route('**/api/account/sessions', (route) =>
    route.fulfill({
      json: {
        sessions: [
          {
            name: 'Chrome on Mac',
            kind: 'computer',
            place: 'Ottawa',
            lastActiveAt: '2026-06-02T12:00:00Z',
            current: true,
          },
        ],
      },
    }),
  );
  await page.route('**/api/account/delivery', (route) =>
    route.fulfill({ json: { email: false, pushKey: null } }),
  );
  await page.route('**/api/account', (route) =>
    answer ? answer(route) : route.fulfill({ json: account }),
  );
}
