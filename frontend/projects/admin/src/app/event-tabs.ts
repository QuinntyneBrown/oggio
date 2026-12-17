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
      gap: 0.25rem;
      margin-top: 1.5rem;
      border-bottom: var(--admin-line);
    }
    a {
      display: inline-flex;
      align-items: center;
      min-height: 2.75rem;
      padding-inline: 0.75rem;
      justify-content: center;
      margin-bottom: -1px;
      color: var(--muted);
      font: var(--secondary);
      font-weight: 600;
      text-decoration: none;
      border-bottom: 2px solid transparent;
    }
    a:hover,
    .current {
      color: var(--ink);
    }
    .current {
      border-bottom-color: currentColor;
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
