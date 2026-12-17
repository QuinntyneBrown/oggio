import { Component, input } from '@angular/core';

import { BrandMark } from '../brand-mark/brand-mark';

/**
 * The wordmark, and what a page puts beside it. It also stands alone while a page opens, so it has
 * the size and place that page gives it and does not move when the page arrives (L2-075).
 */
@Component({
  selector: 'og-header',
  imports: [BrandMark],
  host: { '[class]': 'place()', '[class.avatar]': 'avatar()' },
  styleUrl: './header.scss',
  templateUrl: './header.html',
})
export class Header {
  /** Explore, sign-up and sign-in share the usual header. The shell and Welcome have their own. */
  readonly place = input<'usual' | 'shell' | 'welcome'>('usual');
  /** In the shell, the avatar of a signed-in family makes the row taller on a phone. */
  readonly avatar = input(false);
}
