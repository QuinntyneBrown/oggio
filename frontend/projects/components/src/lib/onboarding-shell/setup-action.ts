import { InjectionToken, type Type } from '@angular/core';

/**
 * The control at the end of setup's header row. The app supplies Privacy for every group (L2-226).
 * It has its own file so that the routes, which name it, do not load the shell on every page.
 */
export const SETUP_ACTION = new InjectionToken<Type<unknown>>('SETUP_ACTION');
