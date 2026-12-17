import { Component, input } from '@angular/core';

@Component({
  styleUrl: './brand-mark.scss',
  selector: 'og-brand-mark',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './brand-mark.html',
})
export class BrandMark {
  readonly label = input('Oggio');
  readonly wordmark = input(false);
  /** `page` heads the pages outside the app: 28px, and 32px from MD. */
  readonly size = input<'md' | 'page' | 'lg' | 'xl'>('md');
  readonly muted = input(false);
}
