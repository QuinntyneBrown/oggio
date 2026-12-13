import { Component, input, model } from '@angular/core';
import { BrandMark } from '../brand-mark/brand-mark';
import type { NavigationItem } from '../navigation';
@Component({
  selector: 'og-top-bar',
  host: { class: 'og-ui' },
  imports: [BrandMark],
  templateUrl: './top-bar.html',
})
export class TopBar {
  readonly home = input('/');
  readonly items = input<readonly NavigationItem[]>([]);
  readonly compact = input(false);
  readonly menu = input(false);
  readonly expanded = model(false);
  protected invert = (v: boolean) => !v;
}
