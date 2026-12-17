import { inject } from '@angular/core';
import { Router, type CanDeactivateFn } from '@angular/router';
import { AdminApi } from './admin-api';

// Shared by every editor that can hold unsaved changes (L2-119).
// An expired session immediately removes the shell and its private outlet.
export const keepChanges: CanDeactivateFn<{ canLeave(): boolean | Promise<boolean> }> = (editor) =>
  !inject(AdminApi).session()?.me ||
  !editor ||
  inject(Router).currentNavigation()?.extras.info === 'draft-created' ||
  editor.canLeave();
