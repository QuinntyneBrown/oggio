import type { Routes } from '@angular/router';
import { SETUP_ACTION } from '@oggio/components';
import { Wizard } from '@oggio/onboarding';
import { Privacy } from '../privacy/privacy';
import { SetupGroup } from './setup-group';

/** L2-226: Privacy ends the header row of every setup group. */
const providers = [{ provide: SETUP_ACTION, useValue: Privacy }];

// This file loads with the first question, so Privacy's dialog is in no other page's download (L2-098).
export const setupRoutes: Routes = [
  {
    path: 'commitments',
    title: 'Regular plans · Oggio',
    data: { step: 'commitments' },
    providers,
    loadComponent: () => import('@oggio/commitments').then((m) => m.Plans),
  },
  {
    path: 'driving',
    title: 'Getting about · Oggio',
    data: { step: 'driving' },
    providers,
    component: SetupGroup,
  },
  {
    path: 'partner',
    title: 'Your partner · Oggio',
    data: { step: 'partner' },
    providers,
    component: SetupGroup,
  },
  {
    path: 'children',
    title: 'Children · Oggio',
    data: { step: 'children' },
    providers,
    component: SetupGroup,
  },
  {
    path: ':key',
    title: 'Household setup · Oggio',
    providers,
    component: Wizard,
  },
];
