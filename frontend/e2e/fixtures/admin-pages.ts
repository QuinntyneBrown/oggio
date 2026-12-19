import { AddEventPage } from '../pages/admin-add-event';
import { EventPickerPage } from '../pages/event-picker';
import { test as base, expect } from './pages';
import { AdminSignInPage } from '../pages/admin-sign-in';
import { AdminShell } from '../pages/admin-shell';
import { AdminEventsPage } from '../pages/admin-events';
import { AdminHomePage } from '../pages/admin-home';
import { AdminImagesPage } from '../pages/admin-images';
import { AdminScorePage } from '../pages/admin-score';
import { AdminDetailsPage } from '../pages/admin-details';
import { AdminAccountsPage } from '../pages/admin-accounts';
import { AdminCarouselsPage } from '../pages/admin-carousels';
import { AdminCollectionPage } from '../pages/admin-collection';
import { AdminDraftPage } from '../pages/admin-draft';
import { AdminCollectionsPage } from '../pages/admin-collections';
import { AdminRestaurantsPage } from '../pages/admin-restaurants';
import { AdminTagFieldPage } from '../pages/admin-tag-field';
import { AdminTagFilterPage } from '../pages/admin-tag-filter';
import { AdminSwipePage } from '../pages/admin-swipe';
import { AdminSwipeStagePage } from '../pages/admin-swipe-stage';
import { AdminInlineImagePage } from '../pages/admin-inline-image';
import { AdminTagsPage } from '../pages/admin-tags';
import { AdminManageTagsPage } from '../pages/admin-manage-tags';

export const test = base.extend<{
  signIn: AdminSignInPage;
  shell: AdminShell;
  editor: AddEventPage;
  events: AdminEventsPage;
  home: AdminHomePage;
  picker: EventPickerPage;
  images: AdminImagesPage;
  scorePage: AdminScorePage;
  detailsPage: AdminDetailsPage;
  accounts: AdminAccountsPage;
  carousels: AdminCarouselsPage;
  collection: AdminCollectionPage;
  collections: AdminCollectionsPage;
  restaurants: AdminRestaurantsPage;
  tagField: AdminTagFieldPage;
  tagFilter: AdminTagFilterPage;
  swipe: AdminSwipePage;
  stage: AdminSwipeStagePage;
  inline: AdminInlineImagePage;
  tagsPage: AdminTagsPage;
  manageTags: AdminManageTagsPage;
  draft: AdminDraftPage;
  /** Refuse one publish request before it reaches the API. */
  failNextPublish: () => Promise<void>;
}>({
  signIn: async ({ page }, use) => use(new AdminSignInPage(page)),
  shell: async ({ page }, use) => use(new AdminShell(page)),
  editor: async ({ page }, use) => use(new AddEventPage(page)),
  events: async ({ page }, use) => use(new AdminEventsPage(page)),
  picker: async ({ page }, use) => use(new EventPickerPage(page)),
  home: async ({ page }, use) => use(new AdminHomePage(page)),
  images: async ({ page }, use) => use(new AdminImagesPage(page)),
  scorePage: async ({ page }, use) => use(new AdminScorePage(page)),
  detailsPage: async ({ page }, use) => use(new AdminDetailsPage(page)),
  accounts: async ({ page }, use) => use(new AdminAccountsPage(page)),
  carousels: async ({ page }, use) => use(new AdminCarouselsPage(page)),
  collection: async ({ page }, use) => use(new AdminCollectionPage(page)),
  collections: async ({ page }, use) => use(new AdminCollectionsPage(page)),
  restaurants: async ({ page }, use) => use(new AdminRestaurantsPage(page)),
  tagField: async ({ page }, use) => use(new AdminTagFieldPage(page)),
  tagFilter: async ({ page }, use) => use(new AdminTagFilterPage(page)),
  swipe: async ({ page }, use) => use(new AdminSwipePage(page)),
  stage: async ({ page }, use) => use(new AdminSwipeStagePage(page)),
  inline: async ({ page }, use) => use(new AdminInlineImagePage(page)),
  tagsPage: async ({ page }, use) => use(new AdminTagsPage(page)),
  manageTags: async ({ page }, use) => use(new AdminManageTagsPage(page)),
  draft: async ({ page }, use) => use(new AdminDraftPage(page)),
  failNextPublish: async ({ page }, use) =>
    use(async () => {
      await page.route('**/api/admin/home', (route) => route.fulfill({ status: 503 }), {
        times: 1,
      });
    }),
});

export { expect };
