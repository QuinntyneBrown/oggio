import { Component, input } from '@angular/core';

@Component({
  styleUrl: './skeleton.scss',
  selector: 'og-skeleton',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './skeleton.html',
})
export class Skeleton {
  readonly width = input<string | null>(null);
  readonly height = input<string | null>(null);
  readonly shape = input<'text' | 'title' | 'circle' | 'rect' | 'art' | 'card' | 'row'>('text');
}
