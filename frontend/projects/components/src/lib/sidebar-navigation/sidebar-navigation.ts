import { Destination } from '../destination';
import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import type { NavigationItem } from '../navigation';
@Component({
  styleUrl: './sidebar-navigation.scss',
  selector: 'og-sidebar-navigation',
  host: { class: 'og-ui' },
  imports: [Destination, Icon],
  templateUrl: './sidebar-navigation.html',
})
export class SidebarNavigation {
  readonly items = input.required<readonly NavigationItem[]>();
  readonly label = input('Main');
}
