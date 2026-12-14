import { Component, computed, input } from '@angular/core';
import type { Pick as OutingPick } from '@oggio/api';
type Source = Pick<OutingPick, 'title' | 'url' | 'audience' | 'provider' | 'verifiedToday'>;

@Component({
  selector: 'og-listing-source',
  templateUrl: './listing-source.html',
  styleUrl: './listing-source.scss',
})
export class ListingSource {
  readonly pick = input.required<Source>();
  readonly action = input('See the listing');
  readonly compact = input(false);
  protected readonly listing = computed(() => {
    const { url } = this.pick();
    if (!/^https?:\/\//i.test(url)) return null;
    const parsed = URL.parse(url);
    if (!parsed || parsed.username || parsed.password) return null;
    const host = parsed.hostname.replace(/\.$/, '');
    return {
      url,
      ottawa: host === 'biblioottawalibrary.ca' || host.endsWith('.biblioottawalibrary.ca'),
      toronto:
        host === 'tpl.bibliocommons.com' || host === 'toronto.ca' || host.endsWith('.toronto.ca'),
    };
  });
}
