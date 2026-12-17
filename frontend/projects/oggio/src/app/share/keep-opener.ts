import { DOCUMENT, inject, Injector, Service } from '@angular/core';
import { Title } from '@angular/platform-browser';
import {
  type ActivatedRouteSnapshot,
  BaseRouteReuseStrategy,
  destroyDetachedRouteHandle,
  type DetachedRouteHandle,
  NavigationEnd,
  Router,
  Scroll,
} from '@angular/router';

interface Place {
  url: string;
  title: string;
  scroll: number;
  /** Rows that scroll sideways lose their place once they are out of the page. */
  rows: [Element, number][];
  link: HTMLElement | null;
}

const isShare = (url = '') => url.startsWith('/share/');

/**
 * L2-285 criterion 2: the page that opened Share waits, out of sight, until the family comes back or
 * goes somewhere else. Its search, scroll and focus are then as they were. No other page is kept.
 */
@Service()
export class KeepOpener extends BaseRouteReuseStrategy {
  private readonly injector = inject(Injector);
  private readonly document = inject(DOCUMENT);
  private readonly title = inject(Title);
  private place?: Place;
  private handle?: DetachedRouteHandle;
  private pressed: HTMLElement | null = null;
  private found?: Router;

  constructor() {
    super();
    // A tap does not focus a link on every phone, so remember the one that was pressed.
    this.document.addEventListener(
      'click',
      ({ target }) =>
        (this.pressed = (target as Element).closest<HTMLElement>('a[href^="/share/"]')),
      true,
    );
  }

  /** Asks while the page is still there, which is the last chance to see where it was. */
  override shouldDetach() {
    const navigation = this.router.currentNavigation();
    const from = navigation?.previousNavigation?.finalUrl?.toString();
    if (!from || isShare(from) || !isShare(navigation?.finalUrl?.toString())) return false;
    this.drop();
    this.place = {
      url: from,
      title: this.title.getTitle(),
      scroll: window.scrollY,
      rows: Array.from(this.document.querySelectorAll('ul, ol'), (row): [Element, number] => [
        row,
        row.scrollLeft,
      ]).filter(([, left]) => left),
      link: this.pressed,
    };
    return true;
  }

  override store(_: ActivatedRouteSnapshot, handle: DetachedRouteHandle | null) {
    this.handle = handle ?? undefined;
  }

  override shouldAttach() {
    return (
      !!this.handle && this.router.currentNavigation()?.finalUrl?.toString() === this.place?.url
    );
  }

  override retrieve() {
    return this.shouldAttach() ? this.handle! : null;
  }

  /** The router asks for this service while it is being made, so it is found on first use. */
  private get router() {
    if (!this.found) {
      this.found = this.injector.get(Router);
      this.found.events.subscribe((event) => {
        if (event instanceof NavigationEnd && !isShare(event.urlAfterRedirects)) {
          if (event.urlAfterRedirects !== this.place?.url || this.handle) this.drop();
        }
        // The router puts every page at its top first.
        if (event instanceof Scroll && !this.handle && this.place) {
          const place = this.place;
          this.place = undefined;
          queueMicrotask(() => this.restore(place));
        }
      });
    }
    return this.found;
  }

  private restore({ title, scroll, rows, link }: Place) {
    this.title.setTitle(title);
    for (const [row, left] of rows) row.scrollTo({ left, behavior: 'instant' });
    window.scrollTo({ top: scroll, behavior: 'instant' });
    link?.focus({ preventScroll: true });
  }

  private drop() {
    if (this.handle) destroyDetachedRouteHandle(this.handle);
    this.handle = this.place = undefined;
  }
}
