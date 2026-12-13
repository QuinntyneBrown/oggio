import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import type { NavigationItem } from '../navigation';
@Component({
  selector: 'og-bottom-navigation',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './bottom-navigation.html',
})
export class BottomNavigation {
  readonly items = input.required<readonly NavigationItem[]>();
  readonly label = input('Main');
}
