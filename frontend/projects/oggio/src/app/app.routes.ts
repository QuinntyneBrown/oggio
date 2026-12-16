import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { FAMILY } from '@oggio/api';
import { Today } from '@oggio/today';
import { Welcome } from './welcome/welcome';
import { backendForToday, startToday } from './today-head-start';

const resume: CanActivateFn = async (route) => {
  const router = inject(Router);
  const api = inject(FAMILY);
  const welcome = route.routeConfig?.path === '';
  if (route.routeConfig?.path === 'today') startToday(backendForToday());
  if (welcome && router.currentNavigation()?.extras.info === 'deleted') return true;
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
    if (welcome) return !!state.next || router.createUrlTree(['/today']);
    const key = route.data['step'] ?? route.paramMap.get('key');
    // Older saved links to individual questions still open the original form.
    if (key === 'about' && state.steps.some((s) => s.key === 'name')) return true;
    if ((key === 'name' || key === 'home') && route.queryParamMap.get('from') !== 'household')
      return router.createUrlTree(['/setup/about']);
    if (key && state.steps.some((s) => s.key === key)) return true;
    if (state.next) return router.createUrlTree(['/setup', state.next]);
    return key ? router.createUrlTree(['/today']) : true;
  } catch {
    return router.createUrlTree(['/unavailable']);
  }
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
