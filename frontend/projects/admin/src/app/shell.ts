import { Component, computed, ElementRef, inject, viewChild } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Alert, AppearanceSwitch, Avatar, BrandMark, Icon, SkipLink } from '@oggio/components';
import { Action, AdminApi } from './admin-api';
import { MoreTab, type AdminDestination } from './more-tab';

@Component({
  selector: 'og-admin-shell',
  imports: [
    AppearanceSwitch,
    Avatar,
    BrandMark,
    Icon,
    MoreTab,
    SkipLink,
    Alert,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
  ],
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
  host: { '(focusin)': 'leave($event)' },
})
export class Shell {
  private readonly router = inject(Router);
  private readonly api = inject(AdminApi);
  protected readonly session = this.api.session;
  protected readonly task = new Action();
  /** A phone's bar has room for five tabs. With more destinations, those marked `more` move into a menu. */
  protected readonly links = computed<readonly AdminDestination[]>(() => {
    const collections = !!this.session()?.collections;
    return [
      { path: '/events', label: 'Events', icon: 'images' },
      { path: '/jobs', label: 'Sources', icon: 'refresh', more: collections },
      { path: '/carousels', label: 'Carousels', icon: 'grid' },
      ...(collections
        ? [
            { path: '/collections', label: 'Collections', icon: 'layers' as const },
            { path: '/tags', label: 'Tags', icon: 'search' as const, more: true },
            { path: '/restaurants', label: 'Restaurants', icon: 'map-pin' as const, more: true },
          ]
        : []),
      { path: '/home-page', label: 'Home page', icon: 'home' },
      { path: '/admins', label: 'Admins', icon: 'users', more: collections },
    ];
  });
  private readonly panel = viewChild<ElementRef<HTMLElement>>('panel');
  private readonly account = viewChild<ElementRef<HTMLButtonElement>>('account');
  private readonly outlet = viewChild.required(RouterOutlet);
  /** Close the account panel when focus goes elsewhere, so it never covers what has focus. */
  protected leave(event: FocusEvent) {
    const panel = this.panel()?.nativeElement;
    const next = event.target as Element;
    if (!panel?.matches(':popover-open') || panel.contains(next)) return;
    if (!next.matches('[popovertarget]')) panel.hidePopover();
  }
  protected async signOut() {
    await this.task.run(async () => {
      // Sign-out clears the session before router guards run.
      const view = this.outlet().component as { canLeave?: () => boolean | Promise<boolean> };
      if (view.canLeave && !(await view.canLeave())) return;
      await this.api.signOut();
      await this.router.navigateByUrl('/sign-in?state=signed-out', { replaceUrl: true });
    });
    // A discard dialog closes the popover. Keep a failed sign-out visible and reachable.
    const panel = this.panel()?.nativeElement;
    const account = this.account()?.nativeElement;
    if (this.task.error() && panel && account && !panel.matches(':popover-open')) {
      account.focus();
      panel.showPopover({ source: account });
    }
  }
}
