import { Component, input } from '@angular/core';
import { SkipLink } from '../skip-link/skip-link';
import { SidebarNavigation } from '../sidebar-navigation/sidebar-navigation';
import { BottomNavigation } from '../bottom-navigation/bottom-navigation';
import { TopBar } from '../top-bar/top-bar';
import { BrandMark } from '../brand-mark/brand-mark';
import type { NavigationItem } from '../navigation';
@Component({
  selector: 'og-app-shell',
  host: { class: 'og-ui' },
  imports: [SkipLink, SidebarNavigation, BottomNavigation, TopBar, BrandMark],
  templateUrl: './app-shell.html',
})
export class AppShell {
  readonly items = input.required<readonly NavigationItem[]>();
  readonly home = input('/');
  readonly mainId = input('main');
  readonly date = input('');
  readonly wide = input(false);
}
