import { chromium, type BrowserContext } from '@playwright/test';
import { test as base } from './pages';
import { familyHost, signInFamily } from './family-sign-in';
import { AccountPage } from '../pages/account';

// A regular, temporary Chrome profile can register with the push service. Incognito cannot.
export const test = base.extend<{ second: AccountPage }>({
  context: async ({}, use) => {
    const profile = await freshProfile();
    try {
      await use(profile);
    } finally {
      await dispose(profile);
    }
  },
  second: async ({ page }, use) => {
    await signInFamily(page, 'birch', 'sign-up');
    await page.waitForURL('**/setup/about');
    const other = await freshProfile();
    try {
      const tab = await other.newPage();
      await signInFamily(tab, 'birch', 'sign-in', '/account');
      await tab.waitForURL('**/account');
      await use(new AccountPage(tab));
    } finally {
      await dispose(other);
    }
  },
});

async function dispose(profile: BrowserContext) {
  // A failed assertion can leave an endpoint registered. Clean it up before deleting the profile.
  const tab = profile.pages().find((page) => page.url().startsWith(familyHost + '/'));
  try {
    await tab?.evaluate(async () => {
      const registration = await navigator.serviceWorker.getRegistration();
      await (await registration?.pushManager.getSubscription())?.unsubscribe();
      await registration?.unregister();
    });
  } finally {
    await profile.close();
  }
}

async function freshProfile() {
  const profile = await chromium.launchPersistentContext('', {
    channel: 'chrome',
    headless: true,
    baseURL: familyHost,
    ignoreDefaultArgs: ['--disable-background-networking'],
    viewport: { width: 390, height: 844 },
  });
  await profile.grantPermissions(['notifications'], { origin: familyHost });
  return profile;
}

export { expect } from './pages';
