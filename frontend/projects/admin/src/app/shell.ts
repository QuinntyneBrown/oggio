import { Component, ElementRef, inject, viewChild } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AppearanceSwitch, Avatar, BrandMark, Icon, SkipLink, Alert } from '@oggio/components';
import { Action, AdminApi } from './admin-api';

@Component({
  selector: 'og-admin-shell',
  imports: [
    AppearanceSwitch,
    Avatar,
    BrandMark,
    Icon,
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
  protected readonly links = [
    { path: '/events', label: 'Events', icon: 'images' },
    { path: '/home-page', label: 'Home page', icon: 'home' },
    { path: '/admins', label: 'Admins', icon: 'users' },
  ] as const;
  private readonly panel = viewChild<ElementRef<HTMLElement>>('panel');
  /** Close the account panel when focus goes elsewhere, so it never covers what has focus. */
  protected leave(event: FocusEvent) {
    const panel = this.panel()?.nativeElement;
    const next = event.target as Element;
    if (!panel?.matches(':popover-open') || panel.contains(next)) return;
    if (!next.matches('[popovertarget]')) panel.hidePopover();
  }
  protected signOut() {
    return this.task.run(async () => {
      await this.api.signOut();
      await this.router.navigateByUrl('/sign-in?state=signed-out', { replaceUrl: true });
    });
  }
}
