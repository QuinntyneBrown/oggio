import { test as base } from '@playwright/test';
import { AheadPage } from '../pages/ahead';
import { HouseholdPage } from '../pages/household';
import { PlansPage } from '../pages/plans';
import { PublicCalendars } from '../pages/public-calendars';
import { SetupPage } from '../pages/setup';
import { TodayPage } from '../pages/today';
import { UnavailablePage } from '../pages/unavailable';
import { WelcomePage } from '../pages/welcome';

export interface Pages {
  welcome: WelcomePage;
  setup: SetupPage;
  today: TodayPage;
  ahead: AheadPage;
  plans: PlansPage;
  household: HouseholdPage;
  unavailable: UnavailablePage;
  calendars: PublicCalendars;
}

/**
 * Test-scoped Page Objects with no API mocks, for live tests and for specs that route
 * the API themselves.
 */
export const test = base.extend<Pages>({
  welcome: async ({ page }, use) => use(new WelcomePage(page)),
  setup: async ({ page }, use) => use(new SetupPage(page)),
  today: async ({ page }, use) => use(new TodayPage(page)),
  ahead: async ({ page }, use) => use(new AheadPage(page)),
  plans: async ({ page }, use) => use(new PlansPage(page)),
  household: async ({ page }, use) => use(new HouseholdPage(page)),
  unavailable: async ({ page }, use) => use(new UnavailablePage(page)),
  calendars: async ({ page }, use) => use(new PublicCalendars(page)),
});

export { expect } from '@playwright/test';
