import { Component, input } from '@angular/core';

@Component({
  selector: 'og-skeleton',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './skeleton.html',
})
export class Skeleton {
  readonly shape = input<'text' | 'title' | 'circle' | 'rect' | 'art' | 'row'>('text');
}
