import { Component, computed, input } from '@angular/core';
import type { Pick } from '@oggio/api';

@Component({
  selector: 'og-listing-source',
  templateUrl: './listing-source.html',
  styleUrl: './listing-source.scss',
})
export class ListingSource {
  readonly pick = input.required<Pick>();
  readonly action = input('See the listing');
  readonly compact = input(false);
  protected readonly listingUrl = computed(() => {
    const url = this.pick().url;
    return /^https?:\/\//i.test(url) ? url : null;
  });
}
