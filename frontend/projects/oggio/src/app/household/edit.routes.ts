import type { Routes } from '@angular/router';
import { sections } from './answers';
import { Edit } from './edit';

// Distinct routes give each section a fresh form and drop any unsaved edits on navigation.
export const editRoutes: Routes = [
  ...Object.entries(sections).map(([group, title]) => ({
    path: group,
    title: title + ' · Your household · Oggio',
    data: { group },
    component: Edit,
  })),
  {
    path: 'children/:child/name',
    title: 'First name · Your household · Oggio',
    data: { group: 'child-name' },
    component: Edit,
  },
  { path: '**', redirectTo: '/household' },
];
