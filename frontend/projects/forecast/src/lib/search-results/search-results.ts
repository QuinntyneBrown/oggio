import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  viewChildren,
} from '@angular/core';
import { DecimalPipe, formatDate } from '@angular/common';
import { Button, Icon, ListingSource } from '@oggio/components';
import type { SearchEvent } from '../search/event-index';

const batch = 8;
function clock(instant: string) {
  const hour = Number(instant.slice(11, 13));
  return (hour % 12 || 12) + ':' + instant.slice(14, 16) + (hour >= 12 ? ' pm' : ' am');
}

@Component({
  imports: [Button, DecimalPipe, Icon, ListingSource],
  selector: 'og-search-results',
  styleUrl: './search-results.scss',
  templateUrl: './search-results.html',
})
export class SearchResults {
  readonly events = input.required<SearchEvent[]>();
  readonly ids = input.required<number[]>();
  readonly search = input.required<unknown>();
  readonly travel = input.required<string>();
  private readonly injector = inject(Injector);
  private readonly headings = viewChildren<ElementRef<HTMLElement>>('itemHeading');
  protected readonly limit = linkedSignal({ source: this.search, computation: () => batch });
  protected readonly visible = computed(() =>
    this.ids()
      .slice(0, this.limit())
      .map((id) => {
        const item = this.events()[id];
        const day = formatDate(item.start.slice(0, 10), 'EEE, MMM d', 'en');
        const price =
          item.price === null ? 'Check price' : item.price === 0 ? 'Free' : '$' + item.price;
        const end = item.end
          ? ' – ' +
            clock(item.end) +
            (item.end.slice(0, 10) === item.start.slice(0, 10) ? '' : ' next day')
          : ' · end unlisted';
        return {
          id,
          item,
          day,
          when: item.start.length === 10 ? 'Date only · check start time' : clock(item.start) + end,
          price,
        };
      }),
  );

  protected more() {
    const first = this.limit();
    this.limit.update((value) => value + batch);
    afterNextRender(() => this.headings()[first]?.nativeElement.focus(), {
      injector: this.injector,
    });
  }
}
