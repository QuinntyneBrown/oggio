import { Injectable, inject } from '@angular/core';
import { Router, type UrlTree } from '@angular/router';

/** Where the Events list was when an event was opened from it (L2-402). */
export interface EventsPlace {
  /** The list's address, with its search, tab, tags and query. */
  readonly url: string;
  /** The event that was opened. */
  readonly event: string;
  /** How far the window was scrolled. */
  readonly scroll: number;
  /** Where the opened event's row stood in the window, when it was in the page (L2-403). */
  readonly top: number | null;
}

/**
 * Remembers the Events list as it was left, so that "< Events" on an event's pages and the
 * browser's Back both return to it. Held in memory: a direct link or a reload starts afresh.
 */
@Injectable({ providedIn: 'root' })
export class EventsReturn {
  private readonly router = inject(Router);
  private place: EventsPlace | null = null;

  leave(place: EventsPlace) {
    this.place = place;
  }

  /** The way back from an event's pages: the list as it was left, or the plain list. */
  link(event: string): UrlTree {
    return this.router.parseUrl(this.place?.event === event ? this.place.url : '/events');
  }

  /** The place to restore when the list opens at the address it was left at. */
  find(url: string) {
    return this.place?.url === url ? this.place : null;
  }
}
