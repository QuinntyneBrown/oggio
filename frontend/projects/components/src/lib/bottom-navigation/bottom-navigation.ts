import { Destination } from '../destination';
import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import type { NavigationItem } from '../navigation';
@Component({
  styleUrl: './bottom-navigation.scss',
  selector: 'og-bottom-navigation',
  host: { class: 'og-ui' },
  imports: [Destination, Icon],
  templateUrl: './bottom-navigation.html',
})
export class BottomNavigation {
  readonly items = input.required<readonly NavigationItem[]>();
  readonly label = input('Main');
}
