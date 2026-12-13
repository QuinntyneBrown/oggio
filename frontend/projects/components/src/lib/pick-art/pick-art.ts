import { Component, input, linkedSignal } from '@angular/core';
import { NgOptimizedImage } from '@angular/common';
import { Landscape } from '../landscape/landscape';

@Component({
  selector: 'og-pick-art',
  imports: [Landscape, NgOptimizedImage],
  host: { 'aria-hidden': 'true', '[attr.data-size]': 'size()', '[class.photo]': '!!source()' },
  styleUrl: './pick-art.scss',
  template: `
    @if (source(); as path) {
      <img [ngSrc]="path" alt="" fill [priority]="size() === 'lead'" (error)="source.set(null)" />
    } @else {
      <og-landscape />
    }
  `,
})
export class PickArt {
  readonly imagePath = input<string | null>();
  readonly size = input<'lead' | 'thumb' | 'small'>('lead');
  protected readonly source = linkedSignal(() => {
    const path = this.imagePath();
    return path?.startsWith('/images/') ? path : null;
  });
}
