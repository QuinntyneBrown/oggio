import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { FAMILY } from '@oggio/api';

const resume: CanActivateFn = async (route) => {
  const router = inject(Router);
  const state = await inject(FAMILY).open();
  const key = route.paramMap.get('key');
  if (key && state.steps.some((s) => s.key === key)) return true;
  if (state.next) return router.createUrlTree(['/setup', state.next]);
  return key || !route.url.length ? router.createUrlTree(['/today']) : true;
};
export const routes: Routes = [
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
