import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter, RouteReuseStrategy, withInMemoryScrolling } from '@angular/router';
import { ACCOUNTS, AccountsClient, FamilyClient, FAMILY } from '@oggio/api';
import { routes } from './app.routes';
import { KeepOpener } from './share/keep-opener';
import { todayHeadStart } from './today-head-start';
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withInMemoryScrolling({ scrollPositionRestoration: 'top' })),
    { provide: RouteReuseStrategy, useExisting: KeepOpener },
    provideHttpClient(withInterceptors([todayHeadStart])),
    { provide: FAMILY, useExisting: FamilyClient },
    { provide: ACCOUNTS, useExisting: AccountsClient },
  ],
};
