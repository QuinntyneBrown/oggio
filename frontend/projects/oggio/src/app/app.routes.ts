import { inject } from '@angular/core';
import { CanActivateFn, CanMatchFn, Router, Routes } from '@angular/router';
import {
  ACCOUNTS,
  FAMILY,
  returnAddress,
  setupDestination,
  setupGroupKey,
  setupRoute,
  SharingClient,
} from '@oggio/api';
import { Today } from '@oggio/today';
import { NOT_INTERESTED } from '@oggio/components';
import { NotInterested } from './not-interested/not-interested-host';
import type { AccountPage } from './account/account';
import { Welcome } from './welcome/welcome';
import { backendForToday, startToday } from './today-head-start';

const resume: CanActivateFn = async (route) => {
  const router = inject(Router);
  const api = inject(FAMILY);
  const welcome = route.routeConfig?.path === '';
  // Only Welcome asks who is signed in.
  const accounts = welcome ? inject(ACCOUNTS) : undefined;
  if (route.routeConfig?.path === 'today') startToday(backendForToday());
  // Welcome confirms a deletion or a sign-out once, whatever the browser still holds (L2-004, L2-171).
  const arrival = router.currentNavigation()?.extras.info;
  if (welcome && (arrival === 'deleted' || arrival === 'signed-out')) return true;
  try {
    const state = await api.restore();
    if (!state) return welcome || router.createUrlTree(['/']);
    const pendingEdit =
      state.returnToHousehold && (state.next === 'partner' || state.next === 'children');
    const resumeSetup = () => setupDestination(router, setupRoute(state), route);
    const group = route.data['group'];
    if (pendingEdit && !group && route.routeConfig?.path !== 'household') return resumeSetup();
    if (group) {
      if (state.next && !pendingEdit) return resumeSetup();
      const home = state.steps.find((step) => step.key === 'home')?.values?.[0] ?? '';
      const child = route.paramMap.get('child');
      if (
        (group === 'partner' && !home.includes('partner')) ||
        (group === 'children' && !home.includes('kids')) ||
        (group === 'child-name' &&
          (!child ||
            !/^(?:[1-9]|10)$/.test(child) ||
            !state.steps.some(
              (step) => step.key === 'child' + child + '-name' && step.values?.[0],
            )))
      )
        return router.createUrlTree(['/household']);
      return true;
    }
    if (pendingEdit) return true;
    if (welcome) {
      if (!state.next) return router.createUrlTree(['/today']);
      // L2-159: a signed-in family goes straight to its question. Others see Welcome back.
      // Accounts are optional, so a failed check reads as not signed in.
      const signedIn = await accounts?.identify().then(Boolean, () => false);
      return signedIn ? resumeSetup() : true;
    }
    const key = route.data['step'] ?? route.paramMap.get('key');
    // Old field links resolve to the saved group even if the field is in the current view.
    if (
      key &&
      key === setupGroupKey(key) &&
      state.steps.some((s) => setupGroupKey(s.key) === key)
    ) {
      // A saved Household bookmark must use the editor, which keeps today's picks.
      if (!state.next && key !== 'commitments' && route.queryParamMap.get('from') === 'household')
        return router.createUrlTree(['/household/edit', key]);
      return true;
    }
    if (key || state.next) return resumeSetup();
    return true;
  } catch {
    return router.createUrlTree(['/unavailable']);
  }
};
/** L2-152: a browser that is already signed in has no use for the sign-in pages. */
const signedOut: CanActivateFn = async () => {
  const router = inject(Router);
  const family = inject(FAMILY);
  try {
    if (!(await inject(ACCOUNTS).identify())) return true;
    const state = await family.restore();
    return router.createUrlTree(state ? setupRoute(state) : ['/today']);
  } catch {
    // Accounts are optional: a failed check never blocks the page that explains the failure.
    return true;
  }
};
/** L2-175: My Account opens only for a signed-in browser. Others sign in first and come back. */
const signedIn: CanActivateFn = async () => {
  const router = inject(Router);
  const family = inject(FAMILY);
  const accounts = inject(ACCOUNTS);
  accounts.prefetch();
  try {
    if (!(await accounts.identify()))
      return router.createUrlTree(['/sign-in'], { queryParams: { return: '/account' } });
  } catch {
    // The page explains a failed read and still offers Sign out (L2-177).
  }
  // The shell shows its tabs around My Account once the household is finished (L2-169).
  await family.restore().catch(() => undefined);
  return true;
};
/**
 * L2-296: anyone may open an event. A browser that holds a household is shown its shell, so the
 * household is read first. A failed read leaves the visitor's view.
 */
const anyone: CanActivateFn = async () => {
  await inject(FAMILY)
    .restore()
    .catch(() => undefined);
  return true;
};
// L2-309. Leave shared links to the public route unless a signed-in household is ready.
const memberEvent: CanMatchFn = async () => {
  const accounts = inject(ACCOUNTS);
  const family = inject(FAMILY);
  if (!(await accounts.identify().catch(() => null))) return false;
  return (await family.restore().catch(() => undefined))?.next === null;
};

/** L2-311: "Not interested" shows only on a household's own suggestions. */
const hideable = [{ provide: NOT_INTERESTED, useExisting: NotInterested }];
/** L2-285: a share address opens for a signed-in browser while sharing is on. It needs no household. */
const canShare: CanActivateFn = async (_, { url }) => {
  const router = inject(Router);
  const family = inject(FAMILY);
  const accounts = inject(ACCOUNTS);
  const address = returnAddress(url.split(/[?#]/, 1)[0]);
  if (!address || !(await inject(SharingClient).check())) return router.createUrlTree(['/today']);
  try {
    if (!(await accounts.identify()))
      return router.createUrlTree(['/sign-in'], { queryParams: { return: address } });
  } catch {
    // The page explains a failed read.
  }
  await family.restore().catch(() => undefined);
  return true;
};
export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Events in GTA | Oggio',
    canActivate: [resume],
    // The first visit lands here. Bundling it saves two round trips before the first paint.
    component: Welcome,
  },
  {
    path: 'explore',
    title: 'Find local events · Oggio',
    loadComponent: () => import('./explore/explore').then((m) => m.Explore),
  },
  {
    // L2-293: an event's public page. Its title is the event's own, set once the facts arrive.
    path: 'e/:slug',
    canActivate: [anyone],
    loadComponent: () => import('./event/event').then((m) => m.EventPage),
  },
  {
    path: 'unavailable',
    title: 'Unavailable · Oggio',
    loadComponent: () => import('./unavailable/unavailable').then((m) => m.Unavailable),
  },
  {
    path: 'terms',
    title: 'Terms of use · Oggio',
    loadComponent: () => import('./legal-document/legal-document').then((m) => m.LegalDocument),
  },
  {
    path: 'privacy',
    title: 'Privacy policy · Oggio',
    loadComponent: () => import('./legal-document/legal-document').then((m) => m.LegalDocument),
  },
  {
    // L2-192: needs no sign-in and no household. Its title never names the address.
    path: 'unsubscribe',
    title: 'Stop emails · Oggio',
    loadComponent: () => import('./unsubscribe/unsubscribe').then((m) => m.Unsubscribe),
  },
  {
    path: 'sign-in',
    title: 'Sign in · Oggio',
    data: { mode: 'sign-in' },
    canActivate: [signedOut],
    loadComponent: () => import('./auth/auth').then((m) => m.AuthPage),
  },
  {
    path: 'sign-up',
    title: 'Sign up · Oggio',
    data: { mode: 'sign-up' },
    canActivate: [signedOut],
    loadComponent: () => import('./auth/auth').then((m) => m.AuthPage),
  },
  {
    // L2-214: needs a session only to download. Its title never names the link.
    path: 'account/export',
    title: 'Download your data',
    loadComponent: () => import('./export-download/export-download').then((m) => m.ExportDownload),
  },
  {
    path: 'account',
    title: 'My account · Oggio',
    canActivate: [signedIn],
    canDeactivate: [(page: AccountPage) => page.canLeave()],
    loadComponent: () => import('./account/account').then((m) => m.AccountPage),
  },
  // L2-175: any path under /account is My Account.
  { path: 'account', children: [{ path: '**', redirectTo: '/account' }] },
  {
    // Its title never names the event or a person.
    path: 'share/:kind/:id',
    title: 'Share · Oggio',
    canActivate: [canShare],
    loadComponent: () => import('./share/share').then((m) => m.SharePage),
  },
  {
    path: 'household',
    title: 'Household · Oggio',
    canActivate: [resume],
    loadComponent: () => import('./household/household').then((m) => m.Household),
  },
  {
    path: 'household/edit',
    canActivateChild: [resume],
    loadChildren: () => import('./household/edit.routes').then((m) => m.editRoutes),
  },
  {
    path: 'personalisation',
    providers: hideable,
    title: 'Personalisation · Oggio',
    canActivate: [resume],
    loadComponent: () =>
      import('./personalisation/personalisation').then((m) => m.PersonalisationPage),
  },
  { path: 'forecast', pathMatch: 'full', redirectTo: 'ahead' },
  { path: 'commitments', pathMatch: 'full', redirectTo: 'plans' },
  {
    path: 'ahead',
    providers: hideable,
    title: 'Ahead · Oggio',
    canActivate: [resume],
    loadComponent: () => import('@oggio/forecast').then((m) => m.Forecast),
  },
  {
    path: 'setup/commitments',
    title: 'Regular plans · Oggio',
    data: { step: 'commitments' },
    canActivate: [resume],
    loadComponent: () => import('@oggio/commitments').then((m) => m.Plans),
  },
  {
    path: 'plans',
    title: 'Plans · Oggio',
    canActivate: [resume],
    loadComponent: () => import('@oggio/commitments').then((m) => m.Plans),
  },
  {
    path: 'setup/driving',
    data: { step: 'driving' },
    title: 'Getting about · Oggio',
    canActivate: [resume],
    loadComponent: () => import('./setup-group/setup-group').then((m) => m.SetupGroup),
  },
  {
    path: 'setup/partner',
    data: { step: 'partner' },
    title: 'Your partner · Oggio',
    canActivate: [resume],
    loadComponent: () => import('./setup-group/setup-group').then((m) => m.SetupGroup),
  },
  {
    path: 'setup/children',
    data: { step: 'children' },
    title: 'Children · Oggio',
    canActivate: [resume],
    loadComponent: () => import('./setup-group/setup-group').then((m) => m.SetupGroup),
  },
  {
    path: 'setup/:key',
    title: 'Household setup · Oggio',
    canActivate: [resume],
    loadComponent: () => import('@oggio/onboarding').then((m) => m.Wizard),
  },
  {
    path: 'today',
    providers: hideable,
    title: 'Today · Oggio',
    canActivate: [resume],
    // Returning households land here every day, so it ships in the main bundle like Welcome.
    component: Today,
  },
  {
    path: 'films',
    title: 'Coming to theatres · Oggio',
    canActivate: [resume],
    loadComponent: () => import('./films/films').then((m) => m.Films),
  },
  {
    path: 'today/films/:id',
    title: 'Film · Oggio',
    providers: hideable,
    canActivate: [resume],
    loadComponent: () => import('./film/film').then((m) => m.Film),
  },
  {
    path: 'today/carousels/:slug',
    providers: hideable,
    title: 'Today · Oggio',
    canActivate: [resume],
    loadComponent: () => import('./today-carousel/today-carousel').then((m) => m.TodayCarouselPage),
  },
  {
    path: 'e/:slug',
    title: 'Event · Oggio',
    providers: hideable,
    canMatch: [memberEvent],
    loadComponent: () =>
      import('./personalisation/event-suggestions').then((m) => m.EventSuggestions),
  },
  { path: '**', redirectTo: 'today' },
];
