import { Button } from '../button/button';
import { Destination } from '../destination';
import { Component, input, model } from '@angular/core';
import { BrandMark } from '../brand-mark/brand-mark';
import type { NavigationItem } from '../navigation';
@Component({
  styleUrl: './top-bar.scss',
  selector: 'og-top-bar',
  host: { class: 'og-ui', '[class.og-top-bar--sticky]': 'compact()' },
  imports: [Button, Destination, BrandMark],
  templateUrl: './top-bar.html',
})
export class TopBar {
  readonly home = input('/');
  readonly items = input<readonly NavigationItem[]>([]);
  readonly inset = input(true);
  readonly compact = input(false);
  readonly menu = input(false);
  readonly expanded = model(false);
  protected invert = (v: boolean) => !v;
}
