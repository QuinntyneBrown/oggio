import { Destination } from '../destination';
import { Component, input } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { SkipLink } from '../skip-link/skip-link';
import { SidebarNavigation } from '../sidebar-navigation/sidebar-navigation';
import { BottomNavigation } from '../bottom-navigation/bottom-navigation';
import { TopBar } from '../top-bar/top-bar';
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
    NgTemplateOutlet,
    Destination,
    SkipLink,
    SidebarNavigation,
    BottomNavigation,
    TopBar,
    BrandMark,
  ],
  templateUrl: './app-shell.html',
})
export class AppShell {
  readonly enabled = input(true);
  readonly routed = input(false);
  readonly showTop = input(true);
  readonly topNavigation = input(false);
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
}
