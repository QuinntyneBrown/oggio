import { Component, inject, provideBrowserGlobalErrorListeners } from '@angular/core';
import { TAG_STYLES } from '@oggio/components';
import { TagCatalogue } from './app/tag-catalogue';
import {
  HttpErrorResponse,
  provideHttpClient,
  withInterceptors,
  withXhr,
  type HttpInterceptorFn,
} from '@angular/common/http';
import { bootstrapApplication } from '@angular/platform-browser';
import {
  provideRouter,
  Router,
  RouterOutlet,
  withComponentInputBinding,
  withInMemoryScrolling,
  withRouterConfig,
} from '@angular/router';
import { tap } from 'rxjs';
import { routes } from './app/app.routes';
import { AdminApi } from './app/admin-api';

const expired: HttpInterceptorFn = (req, next) => {
  const router = inject(Router),
    api = inject(AdminApi);
  return next(req).pipe(
    tap({
      error: (error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 401 && api.session()?.me) {
          api.session.set(null);
          void router.navigateByUrl('/sign-in?state=expired', { replaceUrl: true });
        }
      },
    }),
  );
};

@Component({
  selector: 'og-admin-root',
  host: { class: 'og-ui' },
  imports: [RouterOutlet],
  template: '<router-outlet />',
})
class AdminApp {}

bootstrapApplication(AdminApp, {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(
      routes,
      withComponentInputBinding(),
      withRouterConfig({ canceledNavigationResolution: 'computed' }),
      withInMemoryScrolling({ scrollPositionRestoration: 'top' }),
    ),
    provideHttpClient(withXhr(), withInterceptors([expired])),
    // Every tag chip shows its colour and meaning, read once for all of Admin (L2-400).
    {
      provide: TAG_STYLES,
      useFactory: () => {
        const catalogue = inject(TagCatalogue);
        void catalogue.ensure();
        return catalogue.styles;
      },
    },
  ],
}).catch((error) => console.error(error));
