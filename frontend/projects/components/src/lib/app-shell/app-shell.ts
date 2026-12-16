import { Destination } from '../destination';
import { Component, input } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { SkipLink } from '../skip-link/skip-link';
import { SidebarNavigation } from '../sidebar-navigation/sidebar-navigation';
import { BottomNavigation } from '../bottom-navigation/bottom-navigation';
import { TopBar } from '../top-bar/top-bar';
import { BrandMark } from '../brand-mark/brand-mark';
import { AppearanceSwitch } from '../appearance/appearance-switch';
import type { NavigationItem } from '../navigation';
@Component({
  styleUrl: './app-shell.scss',
  selector: 'og-app-shell',
  host: { class: 'og-ui' },
  imports: [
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
}
