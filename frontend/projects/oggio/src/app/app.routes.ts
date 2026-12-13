import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { FAMILY } from '@oggio/api';

const resume: CanActivateFn = async (route) => {
  const router = inject(Router);
  const state = await inject(FAMILY)
    .open()
    .catch(() => undefined);
  if (!state) return router.createUrlTree(['/unavailable']);
  const key = route.data['step'] ?? route.paramMap.get('key');
  if (key && state.steps.some((s) => s.key === key)) return true;
  if (state.next) return router.createUrlTree(['/setup', state.next]);
  return key || !route.url.length ? router.createUrlTree(['/today']) : true;
};
export const routes: Routes = [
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
    loadComponent: () => import('@oggio/today').then((m) => m.Today),
  },
  { path: '**', redirectTo: 'today' },
];
