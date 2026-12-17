import { Component, computed, input } from '@angular/core';
import type { Pick as OutingPick } from '@oggio/api';
type Source = Pick<OutingPick, 'title' | 'url' | 'audience' | 'provider' | 'ages'> &
  Partial<Pick<OutingPick, 'verifiedToday' | 'id'>>;

function sourceLink(url: string) {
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
}

export function licenceSources<T extends { url: string; provider?: string | null }>(picks: T[]) {
  const distinct = new Map<string, T>();
  for (const pick of picks) {
    const link = sourceLink(pick.url);
    const key = pick.provider || (link?.ottawa ? 'Ottawa' : link?.toronto ? 'Toronto' : '');
    if (key) distinct.set(key, pick);
  }
  return [...distinct.values()];
}

@Component({
  selector: 'og-listing-source',
  templateUrl: './listing-source.html',
  styleUrl: './listing-source.scss',
})
export class ListingSource {
  readonly pick = input.required<Source>();
  readonly action = input('See the listing');
  readonly compact = input(false);
  readonly linkedTitle = input(false);
  /** When an event nobody verified was last checked. Shown in place of the verified mark. */
  readonly checked = input('');
  readonly mode = input<'default' | 'pick' | 'licence'>('default');
  protected readonly listing = computed(() => sourceLink(this.pick().url));
}
