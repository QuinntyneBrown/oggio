import { Destination } from '../destination';
import { Component, DOCUMENT, ElementRef, effect, inject, input, viewChild } from '@angular/core';
import { SkipLink } from '../skip-link/skip-link';
import { SidebarNavigation } from '../sidebar-navigation/sidebar-navigation';
import { BottomNavigation } from '../bottom-navigation/bottom-navigation';
import { BrandMark } from '../brand-mark/brand-mark';
import { AppearanceSwitch } from '../appearance/appearance-switch';
import { AccountEntry } from '../account-entry/account-entry';
import type { NavigationItem } from '../navigation';

/** The signed-in member behind the shell's account entry. */
export interface ShellAccount {
  name: string;
  photo: string | null;
}
@Component({
  styleUrl: './app-shell.scss',
  selector: 'og-app-shell',
  host: { class: 'og-ui' },
  imports: [
    AccountEntry,
    AppearanceSwitch,
    Destination,
    SkipLink,
    SidebarNavigation,
    BottomNavigation,
    BrandMark,
  ],
  templateUrl: './app-shell.html',
})
export class AppShell {
  readonly enabled = input(true);
  readonly routed = input(false);
  readonly label = input('Main');
  readonly items = input.required<readonly NavigationItem[]>();
  readonly home = input('/');
  readonly mainId = input('main');
  readonly date = input('');
  readonly wide = input(false);
  /** The signed-in member. With none, the shell shows no account entry. */
  readonly account = input<ShellAccount | null>(null);
  /** The account is being read: a circle keeps the entry's place so nothing shifts. */
  readonly accountLoading = input(false);
  /** The account could not be read. Its place is kept, empty, so the bar does not move (L2-174). */
  readonly accountMissing = input(false);
  readonly accountHref = input('/account');
  /** The account page is open. It is not a tab, so no tab is current with it. */
  readonly accountCurrent = input(false);

  private readonly header = viewChild<ElementRef<HTMLElement>>('header');

  constructor() {
    // The header stays pinned. What sticks below it reads its height from --og-header-height.
    const root = inject(DOCUMENT).documentElement;
    effect((onCleanup) => {
      const header = this.header()?.nativeElement;
      if (!header || typeof ResizeObserver === 'undefined') return;
      const measure = new ResizeObserver(() =>
        root.style.setProperty('--og-header-height', `${header.getBoundingClientRect().height}px`),
      );
      measure.observe(header);
      onCleanup(() => {
        measure.disconnect();
        root.style.removeProperty('--og-header-height');
      });
    });
  }
}
