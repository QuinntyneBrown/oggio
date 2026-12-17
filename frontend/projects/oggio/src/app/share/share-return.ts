import { DestroyRef, DOCUMENT, inject } from '@angular/core';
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
 * L2-285 criterion 2: the page Share was opened from, by name. Going back there finds the same Share
 * button again once it is drawn, whether the list scrolls down or sideways. Call in a constructor.
 */
export function shareReturn() {
  const router = inject(Router);
  const document = inject(DOCUMENT);
  const before = router.currentNavigation()?.previousNavigation?.finalUrl?.toString();
  const from = names.find(([path]) => path.test(before ?? ''));
  // Someone who came from an address or from signing in has no page to go back to.
  const home = inject(FAMILY).state() ? '/today' : '/explore';
  const href = from ? before! : home;
  const name = from?.[1] ?? (home === '/today' ? 'today' : 'Explore');
  const own = router.currentNavigation()?.finalUrl?.toString();

  inject(DestroyRef).onDestroy(() => {
    if (!from || router.currentNavigation()?.finalUrl?.toString() !== before) return;
    const until = Date.now() + 3000;
    const find = () => {
      if (router.url !== before && Date.now() > until - 2500) return;
      const link = document.querySelector<HTMLElement>(`a[href="${own}"]`);
      if (!link) return void (Date.now() < until && setTimeout(find, 50));
      // After the page has put its own heading in view.
      setTimeout(() => {
        link.scrollIntoView({ block: 'center', inline: 'center', behavior: 'instant' });
        link.focus({ preventScroll: true });
      }, 50);
    };
    setTimeout(find);
  });
  return { href, label: 'Back to ' + name };
}
