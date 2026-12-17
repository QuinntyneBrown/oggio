import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  input,
  type ResourceRef,
  signal,
  viewChild,
} from '@angular/core';
import { outingRefresh, type DiscoveryWindow } from '@oggio/api';
import { Button, InlineMessage, Link } from '@oggio/components';
import { EventSearch } from '../event-search/event-search';
import { everyMinute } from '../every-minute';
import { emptyFilters } from '../search/intent';

/** Find outings in Ahead: what fits the household in this period, ready to search. */
@Component({
  imports: [Button, EventSearch, InlineMessage, Link],
  selector: 'og-discover',
  styleUrl: './discover.scss',
  templateUrl: './discover.html',
})
export class Discover {
  readonly listings = input.required<ResourceRef<DiscoveryWindow | undefined>>();
  readonly initialDay = input('');
  private readonly heading = viewChild.required<ElementRef<HTMLHeadingElement>>('heading');
  protected readonly filters = signal(emptyFilters());
  protected readonly refresh = outingRefresh(() => this.listings().reload());
  protected readonly window = computed(() => {
    const source = this.listings();
    return source.hasValue() ? source.value() : undefined;
  });
  private received = 0;

  constructor() {
    afterNextRender(() => this.heading().nativeElement.focus());
    const check = () => this.checkAge();
    effect((onCleanup) => {
      const data = this.window();
      this.received = Date.now();
      if (!data?.awaitingCalendars) return;
      const startup = setTimeout(check, 20_050);
      onCleanup(() => clearTimeout(startup));
    });
    everyMinute(check);
  }

  ngOnInit() {
    this.filters.set(emptyFilters(this.initialDay()));
  }

  private checkAge() {
    const data = this.window();
    if (document.hidden || !data || this.listings().isLoading()) return;
    const interval = data.awaitingCalendars ? 20_000 : 2 * 60 * 60_000;
    if (Date.now() - this.received >= interval) this.refresh.request();
  }
}
