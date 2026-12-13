import { Landscape } from '../landscape/landscape';
import { Component, input } from '@angular/core';
@Component({
  imports: [Landscape],
  styleUrl: './illustration.scss',
  selector: 'og-illustration',
  host: { class: 'og-ui' },
  templateUrl: './illustration.html',
})
export class Illustration {
  readonly leaf = input(false);
  readonly size = input<'pick' | 'thumb' | 'sm' | 'full'>('pick');
}
