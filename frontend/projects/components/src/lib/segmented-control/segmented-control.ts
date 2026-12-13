import { Component, input, model } from '@angular/core';
import { Tabs } from '../tabs/tabs';
import type { TabItem, NavigationItem } from '../navigation';
@Component({
  styleUrl: './segmented-control.scss',
  selector: 'og-segmented-control',
  host: { class: 'og-ui' },
  imports: [Tabs],
  templateUrl: './segmented-control.html',
})
export class SegmentedControl {
  readonly label = input('Range');
  readonly items = input<readonly TabItem[]>([]);
  readonly links = input<readonly NavigationItem[]>([]);
  readonly selected = model(0);
}
