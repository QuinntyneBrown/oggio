import { Component, computed, ElementRef, inject, input, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { Icon, type IconName } from '@oggio/components';
import { filter, map } from 'rxjs';

export interface AdminDestination {
  path: string;
  label: string;
  icon: IconName;
  /** Under More on a phone. */
  more?: boolean;
}

/** The last tab of a phone's bar: a menu with the destinations the bar has no room for (L2-325 criterion 2). */
@Component({
  selector: 'og-more-tab',
  imports: [Icon, RouterLink, RouterLinkActive],
  template: `
    <details #menu>
      <summary [class.active]="inside()"><og-icon name="more" />More</summary>
      <div class="more-menu">
        @for (item of rest(); track item.path) {
          <a
            [routerLink]="item.path"
            routerLinkActive="active"
            ariaCurrentWhenActive="page"
            (click)="menu.open = false"
            ><og-icon [name]="item.icon" />{{ item.label }}</a
          >
        }
      </div>
    </details>
  `,
  styleUrl: './more-tab.scss',
  host: {
    '(keydown.escape)': 'close()',
    '(document:click)': 'leave($event)',
    '(focusout)': 'leave($event)',
  },
})
export class MoreTab {
  readonly links = input.required<readonly AdminDestination[]>();
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly menu = viewChild.required<ElementRef<HTMLDetailsElement>>('menu');
  protected readonly rest = computed(() => this.links().filter((item) => item.more));
  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );
  /** One of its pages is open, so the tab is the current one. */
  protected readonly inside = computed(() =>
    this.rest().some((item) => this.url().split(/[?#]/)[0].startsWith(item.path)),
  );

  protected close() {
    const menu = this.menu().nativeElement;
    if (!menu.open) return;
    menu.open = false;
    menu.querySelector('summary')!.focus();
  }
  /** A press or the focus going anywhere else closes the menu, so it never covers what has focus. */
  protected leave(event: Event) {
    const to = event instanceof FocusEvent ? event.relatedTarget : event.target;
    if (to && !this.host.contains(to as Node)) this.menu().nativeElement.open = false;
  }
}
