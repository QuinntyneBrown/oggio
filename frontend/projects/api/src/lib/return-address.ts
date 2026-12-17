import type { Router } from '@angular/router';
import { setupGroupKey } from './household';

const pages = new Set([
  '/',
  '/today',
  '/ahead',
  '/plans',
  '/household',
  '/account',
  '/account/export',
  '/explore',
  '/films',
  '/terms',
  '/privacy',
  '/unavailable',
  '/forecast',
  '/commitments',
]);

/** L2-163: match the server's exact family routes even after someone edits a setup URL. */
export function returnAddress(value: string | null): string | null {
  if (!value || value.length > 256 || /\s/.test(value)) return null;
  try {
    if (/[\p{Cc}\\\uFFFD]/u.test(decodeURIComponent(value))) return null;
  } catch {
    return null;
  }
  const path = value.split(/[?#]/, 1)[0];
  if (/^\/share\/(event\/([\da-f]{16}|[\da-f]{64})|film\/-?\d{1,10})$/i.test(path)) return value;
  if (pages.has(path) || /^\/household\/edit\/children\/([1-9]|10)\/name$/.test(path)) return value;
  const group = /^\/(setup|household\/edit)\/([a-z]+)$/.exec(path);
  if (!group || setupGroupKey(group[2]) !== group[2]) return null;
  return group[1] === 'setup' || group[2] !== 'commitments' ? value : null;
}

/** Carry only a valid destination through setup. On its last save, open it in place of the default. */
export function setupDestination(
  router: Router,
  commands: string[],
  route = router.routerState.snapshot.root,
) {
  const destination = returnAddress(route.queryParamMap.get('return'));
  if (!destination) return router.createUrlTree(commands);
  if (commands[0] === '/today' || commands[0] === '/household') return router.parseUrl(destination);
  return router.createUrlTree(commands, { queryParams: { return: destination } });
}
