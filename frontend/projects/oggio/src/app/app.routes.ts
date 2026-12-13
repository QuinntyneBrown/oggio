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
    loadComponent: () => import('./unavailable/unavailable').then((m) => m.Unavailable),
  },
  {
    path: 'household',
    canActivate: [resume],
    loadComponent: () => import('./household/household').then((m) => m.Household),
  },
  { path: 'forecast', pathMatch: 'full', redirectTo: 'ahead' },
  { path: 'commitments', pathMatch: 'full', redirectTo: 'plans' },
  {
    path: 'ahead',
    canActivate: [resume],
    loadComponent: () => import('@oggio/forecast').then((m) => m.Forecast),
  },
  {
    path: 'setup/commitments',
    data: { step: 'commitments' },
    canActivate: [resume],
    loadComponent: () => import('@oggio/commitments').then((m) => m.Plans),
  },
  {
    path: 'plans',
    canActivate: [resume],
    loadComponent: () => import('@oggio/commitments').then((m) => m.Plans),
  },
  {
    path: 'setup/:key',
    canActivate: [resume],
    loadComponent: () => import('@oggio/onboarding').then((m) => m.Wizard),
  },
  {
    path: 'today',
    canActivate: [resume],
    loadComponent: () => import('@oggio/today').then((m) => m.Today),
  },
  { path: '**', redirectTo: 'today' },
];
