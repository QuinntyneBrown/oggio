import { Component, input } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

/** The views of one event. */
@Component({
  selector: 'og-event-tabs',
  imports: [RouterLink, RouterLinkActive],
  template: `<nav aria-label="Event">
    @for (view of views; track view.path) {
      <a
        [routerLink]="['/events', event(), view.path]"
        routerLinkActive="current"
        ariaCurrentWhenActive="page"
        >{{ view.label }}</a
      >
    }
  </nav>`,
  styles: `
    nav {
      display: flex;
      gap: 1.5rem;
      margin-top: 1.25rem;
      border-bottom: var(--admin-line);
    }
    a {
      display: inline-flex;
      align-items: center;
      min-height: 3rem;
      min-width: 3rem;
      justify-content: center;
      color: var(--muted);
      font-weight: 600;
      text-decoration: none;
      border-bottom: 0.1875rem solid transparent;
    }
    .current {
      color: var(--ink);
      border-bottom-color: var(--admin-accent);
    }
  `,
})
export class EventTabs {
  readonly event = input.required<string>();
  protected readonly views = [
    { path: 'images', label: 'Images' },
    { path: 'score', label: 'Score' },
    { path: 'details', label: 'Details' },
  ];
}
