import { expect, type Page } from '@playwright/test';
import { SignInPage } from '../pages/sign-in';

/** Only the test host accepts the fictional provider's one-use codes. Each context keeps its own cookies. */
export const familyHost = 'http://localhost:4786';

export async function signInFamily(
  page: Page,
  person: string,
  mode: 'sign-in' | 'sign-up' = 'sign-in',
  returnTo?: string,
) {
  if (!/^[a-z]{1,24}$/.test(person)) throw new Error('Use a short fictional identity.');
  let trips = 0;
  await page.route('https://accounts.google.com/**', async (route) => {
    if (++trips > 1) return route.abort();
    const query = new URL(route.request().url()).searchParams;
    const callback = new URL('/auth/google/callback', familyHost);
    expect(query.get('redirect_uri')).toBe(callback.href);
    callback.searchParams.set('code', person + '.' + query.get('nonce'));
    callback.searchParams.set('state', query.get('state')!);
    await route.fulfill({ status: 302, headers: { location: callback.href } });
  });
  const screen = new SignInPage(page);
  await screen.open(mode, returnTo ? '?return=' + encodeURIComponent(returnTo) : '');
  expect(new URL(page.url()).origin).toBe(familyHost);
  await expect(screen.google).toBeEnabled();
  await screen.google.click();
  return () => trips;
}
