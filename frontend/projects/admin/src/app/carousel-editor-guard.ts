import { inject } from '@angular/core';
import type { CanDeactivateFn } from '@angular/router';
import { AdminApi } from './admin-api';
import type { CarouselEditor } from './carousel-editor';

// An expired session immediately removes the shell and its private outlet.
export const keepChanges: CanDeactivateFn<CarouselEditor> = (editor) =>
  !inject(AdminApi).session()?.me || !editor || editor.canLeave();
