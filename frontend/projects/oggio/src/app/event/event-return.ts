import { DOCUMENT, inject, Service } from '@angular/core';
import { NavigationEnd, NavigationStart, Router, Scroll } from '@angular/router';

/** How long to wait for the list to be drawn again before giving up on its old place. */
const patience = 3000;

/**
 * Where a list was left for an event's page, so "Back" puts the family there again (L2-300 5).
 * The list reloads on the way back, so the place is taken up once the page is tall enough.
 */
@Service()
export class EventReturn {
  private readonly window = inject(DOCUMENT).defaultView;
  private left?: { url: string; scroll: number };
  private back = false;

  constructor() {
    const router = inject(Router);
    router.events.subscribe((event) => {
      if (event instanceof NavigationStart) {
        this.back = event.navigationTrigger === 'popstate';
        // Leaving a list for an event. Moving between events keeps the list's place.
        if (event.url.startsWith('/e/') && !router.url.startsWith('/e/'))
          this.left = { url: router.url, scroll: this.window?.scrollY ?? 0 };
      } else if (event instanceof NavigationEnd && !event.urlAfterRedirects.startsWith('/e/')) {
        const left = this.left;
        this.left = undefined;
        if (left && this.back && left.url === event.urlAfterRedirects) this.restore(left.scroll);
      } else if (event instanceof Scroll) this.settled();
    });
  }

  private settled = () => {};

  private async restore(scroll: number) {
    const view = this.window;
    if (!view || !scroll) return;
    // The router scrolls to the top a moment after it arrives. Go back down after that.
    await new Promise<void>((done) => (this.settled = done));
    const until = Date.now() + patience;
    const step = () => {
      const root = view.document.documentElement;
      if (root.scrollHeight - view.innerHeight >= scroll)
        view.scrollTo({ top: scroll, behavior: 'instant' });
      else if (Date.now() < until) view.requestAnimationFrame(step);
    };
    step();
  }
}
