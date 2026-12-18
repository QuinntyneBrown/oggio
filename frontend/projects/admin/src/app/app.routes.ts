import { inject } from '@angular/core';
import { Router, type CanActivateFn, type Routes, type UrlMatcher } from '@angular/router';
import { AdminApi } from './admin-api';
import { keepChanges } from './carousel-editor-guard';

const requireAdmin: CanActivateFn = async () => {
  const api = inject(AdminApi),
    router = inject(Router);
  try {
    return (await api.identify()).me ? true : router.parseUrl('/sign-in');
  } catch {
    api.session.set(null);
    return router.parseUrl('/sign-in?state=unavailable');
  }
};

const requireCollections: CanActivateFn = () =>
  !!inject(AdminApi).session()?.collections || inject(Router).parseUrl('/events');

/** The list of sources, and the list with one of them in a drawer. */
const sources: UrlMatcher = (segments) => {
  if (!segments.length) return { consumed: [] };
  const [path, source] = segments;
  return segments.length === 2 && path.path === 'sources'
    ? { consumed: segments, posParams: { source } }
    : null;
};

export const routes: Routes = [
  {
    path: 'sign-in',
    title: 'Sign in · Oggio Admin',
    loadComponent: () => import('./sign-in').then((m) => m.SignIn),
  },
  // Adding a source fills the window, so these two stand outside the shell.
  {
    path: 'jobs/new',
    title: 'Add a source · Oggio Admin',
    canActivate: [requireAdmin],
    loadComponent: () => import('./source-wizard').then((m) => m.SourceWizard),
  },
  {
    path: 'jobs/sources/:id/edit',
    title: 'Edit source · Oggio Admin',
    canActivate: [requireAdmin],
    loadComponent: () => import('./source-wizard').then((m) => m.SourceWizard),
  },
  {
    // Drawn as the family app draws it, so it has none of Admin's navigation.
    path: 'collections/:id/preview',
    canActivate: [requireAdmin],
    children: [
      {
        path: '',
        title: 'Preview · Oggio Admin',
        canActivate: [requireCollections],
        loadComponent: () => import('./collection-draft').then((m) => m.CollectionDraft),
      },
    ],
  },
  {
    path: '',
    canActivate: [requireAdmin],
    loadComponent: () => import('./shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'events' },
      {
        path: 'restaurants',
        title: 'Restaurants · Oggio Admin',
        loadComponent: () => import('./restaurants').then((m) => m.Restaurants),
      },
      {
        path: 'restaurants/new',
        title: 'Add restaurant · Oggio Admin',
        loadComponent: () => import('./restaurant-form').then((m) => m.RestaurantForm),
      },
      {
        path: 'restaurants/:id',
        title: 'Edit restaurant · Oggio Admin',
        loadComponent: () => import('./restaurant-form').then((m) => m.RestaurantForm),
      },
      {
        path: 'jobs',
        children: [
          {
            path: 'films',
            title: 'Film feed · Oggio Admin',
            loadComponent: () => import('./film-feed/film-feed').then((m) => m.FilmFeed),
          },
          {
            path: 'import',
            title: 'Import events · Oggio Admin',
            loadComponent: () => import('./import-events').then((m) => m.ImportEvents),
          },
          {
            path: 'runs/:id',
            title: 'Run · Oggio Admin',
            loadComponent: () => import('./run').then((m) => m.RunPage),
          },
          {
            // One route for both, so that the list stays as it is behind the drawer.
            matcher: sources,
            title: (route) =>
              (route.paramMap.has('source') ? 'Source' : 'Sources') + ' · Oggio Admin',
            loadComponent: () => import('./jobs').then((m) => m.Jobs),
          },
        ],
      },
      {
        path: 'events',
        title: 'Events · Oggio Admin',
        loadComponent: () => import('./events').then((m) => m.Events),
      },
      {
        path: 'events/new',
        title: 'Add event · Oggio Admin',
        canDeactivate: [keepChanges],
        loadComponent: () => import('./add-event').then((m) => m.AddEvent),
      },
      {
        path: 'events/:id/images',
        title: 'Event images · Oggio Admin',
        loadComponent: () => import('./images').then((m) => m.Images),
      },
      {
        path: 'events/:id/score',
        title: 'Event score · Oggio Admin',
        loadComponent: () => import('./score').then((m) => m.Score),
      },
      {
        path: 'events/:id/details',
        title: 'Event details · Oggio Admin',
        canDeactivate: [keepChanges],
        loadComponent: () => import('./details').then((m) => m.Details),
      },
      {
        path: 'carousels',
        title: 'Carousels · Oggio Admin',
        loadComponent: () => import('./carousels').then((m) => m.Carousels),
      },
      {
        path: 'carousels/new',
        title: 'New carousel · Oggio Admin',
        data: { id: undefined },
        canDeactivate: [keepChanges],
        loadComponent: () => import('./carousel-editor').then((m) => m.CarouselEditor),
      },
      {
        path: 'carousels/:id',
        title: 'Edit carousel · Oggio Admin',
        canDeactivate: [keepChanges],
        loadComponent: () => import('./carousel-editor').then((m) => m.CarouselEditor),
      },
      {
        path: 'collections',
        canActivate: [requireCollections],
        children: [
          {
            path: '',
            title: 'Collections · Oggio Admin',
            loadComponent: () => import('./collections').then((m) => m.Collections),
          },
          {
            path: ':id',
            title: 'Collection · Oggio Admin',
            canDeactivate: [keepChanges],
            loadComponent: () => import('./collection').then((m) => m.Collection),
          },
        ],
      },
      {
        path: 'tags',
        title: 'Tags · Oggio Admin',
        loadComponent: () => import('./tags').then((m) => m.Tags),
      },
      {
        path: 'home-page',
        title: 'Home page · Oggio Admin',
        loadComponent: () => import('./home-page').then((m) => m.HomePage),
      },
      {
        path: 'admins',
        title: 'Admins · Oggio Admin',
        loadComponent: () => import('./admins').then((m) => m.Admins),
      },
    ],
  },
  { path: '**', redirectTo: 'events' },
];
