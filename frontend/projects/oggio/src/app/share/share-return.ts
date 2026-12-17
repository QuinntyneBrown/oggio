import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { FAMILY } from '@oggio/api';

const names: [RegExp, string][] = [
  [/^\/today\/films\//, 'the film'],
  [/^\/today\/carousels\//, 'the list'],
  [/^\/today/, 'today'],
  [/^\/ahead/, 'Ahead'],
  [/^\/explore/, 'Explore'],
];

/**
 * The page Share was opened from, by name. `KeepOpener` puts that page back as it was. Someone who
 * came from an address or from signing in goes to their usual first page. Call in a constructor.
 */
export function shareReturn() {
  const before = inject(Router).currentNavigation()?.previousNavigation?.finalUrl?.toString();
  const from = names.find(([path]) => path.test(before ?? ''));
  if (from) return { href: before!, label: 'Back to ' + from[1] };
  return inject(FAMILY).state()
    ? { href: '/today', label: 'Back to today' }
    : { href: '/explore', label: 'Back to Explore' };
}
