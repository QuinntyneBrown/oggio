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
  readonly size = input<'md' | 'lg' | 'xl'>('md');
  readonly muted = input(false);
}
