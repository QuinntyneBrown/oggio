import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import type { NavigationItem } from '../navigation';
@Component({
  selector: 'og-sidebar-navigation',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './sidebar-navigation.html',
})
export class SidebarNavigation {
  readonly items = input.required<readonly NavigationItem[]>();
  readonly label = input('Main');
}
