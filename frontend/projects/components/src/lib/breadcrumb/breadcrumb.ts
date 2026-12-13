import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import type { NavigationItem } from '../navigation';
@Component({
  styleUrl: './breadcrumb.scss',
  selector: 'og-breadcrumb',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './breadcrumb.html',
})
export class Breadcrumb {
  readonly items = input.required<readonly NavigationItem[]>();
  readonly label = input('Breadcrumb');
}
