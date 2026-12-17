import { inject, Service } from '@angular/core';
import { NavigationEnd, Router, Scroll } from '@angular/router';
import type { CarouselDay } from '@oggio/api';

export interface Left {
  slug: string;
  scroll: number;
  day: CarouselDay;
}

/** Where Today was left for a carousel's page, so coming back puts the family there again. */
@Service()
export class TodayReturn {
  private left?: Left;
  private scrolled = () => {};
  /** Resolves once the router has put the newest page at its top. */
  settled = Promise.resolve();

  constructor() {
    // Going anywhere else is not a return, so forget the place.
    inject(Router).events.subscribe((event) => {
      if (event instanceof NavigationEnd)
        this.settled = new Promise((done) => (this.scrolled = done));
      if (event instanceof Scroll) this.scrolled();
      if (
        event instanceof NavigationEnd &&
        !/^\/(today(\/carousels\/[^/?#]+)?|share\/.+)([?#]|$)/.test(event.urlAfterRedirects)
      )
        this.left = undefined;
    });
  }
  leave(slug: string, day: CarouselDay) {
    this.left = { slug, scroll: window.scrollY, day };
  }
  /** The place that was left, once. */
  take() {
    const left = this.left;
    this.left = undefined;
    return left;
  }
}
