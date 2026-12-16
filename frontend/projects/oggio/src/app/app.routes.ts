import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { ACCOUNTS, FAMILY } from '@oggio/api';
import { Today } from '@oggio/today';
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
    const group = route.data['group'];
    if (pendingEdit && !group && route.routeConfig?.path !== 'household')
      return router.createUrlTree(['/household/edit', state.next]);
    if (group) {
      if (state.next && !pendingEdit) return router.createUrlTree(['/setup', state.next]);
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
      const question = state.next === 'name' || state.next === 'home' ? 'about' : state.next;
      // Accounts are optional, so a failed check reads as not signed in.
      const signedIn = await accounts?.identify().then(Boolean, () => false);
      return signedIn ? router.createUrlTree(['/setup', question]) : true;
    }
    const key = route.data['step'] ?? route.paramMap.get('key');
    // Older saved links to individual questions still open the original form.
    if (key === 'about' && state.steps.some((s) => s.key === 'name')) return true;
    if (key === 'driving' && state.steps.some((s) => s.key === 'cars')) return true;
    if (key === 'partner' && state.steps.some((s) => s.key === 'partner-name')) return true;
    if (key === 'children' && state.steps.some((s) => s.key === 'child1-name')) return true;
    if ((key === 'name' || key === 'home') && route.queryParamMap.get('from') !== 'household')
      return router.createUrlTree(['/setup/about']);
    if (key && state.steps.some((s) => s.key === key)) return true;
    if (state.next) return router.createUrlTree(['/setup', state.next]);
    return key ? router.createUrlTree(['/today']) : true;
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
    const next = (await family.restore())?.next;
    const question = next === 'name' || next === 'home' ? 'about' : next;
    return router.createUrlTree(question ? ['/setup', question] : ['/today']);
  } catch {
    // Accounts are optional: a failed check never blocks the page that explains the failure.
    return true;
  }
};
/** L2-175: My Account opens only for a signed-in browser. Others sign in first and come back. */
const signedIn: CanActivateFn = async () => {
  const router = inject(Router);
  const family = inject(FAMILY);
  try {
    if (!(await inject(ACCOUNTS).identify()))
      return router.createUrlTree(['/sign-in'], { queryParams: { return: '/account' } });
  } catch {
    // The page explains a failed read and still offers Sign out (L2-177).
  }
  // The shell shows its tabs around My Account once the household is finished (L2-169).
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
    title: 'Explore public events · Oggio',
    loadComponent: () => import('./explore/explore').then((m) => m.Explore),
  },
  {
    path: 'unavailable',
    title: 'Unavailable · Oggio',
    loadComponent: () => import('./unavailable/unavailable').then((m) => m.Unavailable),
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
    path: 'account',
    title: 'My account · Oggio',
    canActivate: [signedIn],
    loadComponent: () => import('./account/account').then((m) => m.AccountPage),
  },
  // L2-175: any path under /account is My Account.
  { path: 'account', children: [{ path: '**', redirectTo: '/account' }] },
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
  { path: 'forecast', pathMatch: 'full', redirectTo: 'ahead' },
  { path: 'commitments', pathMatch: 'full', redirectTo: 'plans' },
  {
    path: 'ahead',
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
    title: 'Today · Oggio',
    canActivate: [resume],
    // Returning households land here every day, so it ships in the main bundle like Welcome.
    component: Today,
  },
  { path: '**', redirectTo: 'today' },
];
