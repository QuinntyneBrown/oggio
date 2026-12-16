import { inject } from '@angular/core';
import { Router, type CanDeactivateFn } from '@angular/router';
import { AdminApi } from './admin-api';
import type { CarouselEditor } from './carousel-editor';

// An expired session immediately removes the shell and its private outlet.
export const keepChanges: CanDeactivateFn<CarouselEditor> = (editor) =>
  !inject(AdminApi).session()?.me ||
  !editor ||
  inject(Router).currentNavigation()?.extras.info === 'draft-created' ||
  editor.canLeave();
