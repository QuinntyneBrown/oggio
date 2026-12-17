import { Component, computed, effect, ElementRef, inject, signal, viewChild } from '@angular/core';
import { EventsClient } from '@oggio/api';
import {
  Button,
  Destination,
  EmptyState,
  FormField,
  Header,
  Icon,
  InlineMessage,
  PageHeading,
  Select,
  Skeleton,
  type Choice,
} from '@oggio/components';
import { emptyFilters, EventSearch } from '@oggio/forecast';

/** Every stored event in an area, for anyone (L2-281). It needs no household. */
@Component({
  imports: [
    Button,
    Destination,
    EmptyState,
    EventSearch,
    FormField,
    Header,
    Icon,
    InlineMessage,
    PageHeading,
    Select,
    Skeleton,
  ],
  selector: 'og-explore',
  styleUrl: './explore.scss',
  templateUrl: './explore.html',
})
export class Explore {
  private readonly client = inject(EventsClient);
  private readonly title = viewChild.required<ElementRef<HTMLElement>>('title');
  private readonly findButton = viewChild<Button>('findButton');
  protected readonly areas = this.client.areas();
  protected readonly choices = computed((): Choice[] =>
    this.areas.hasValue()
      ? this.areas.value().map(({ key, name }) => ({ value: key, label: name }))
      : [],
  );
  /** The list usually arrives at once. Mention it only when it doesn't. */
  protected readonly slow = signal(false);
  protected readonly area = signal('');
  /** The area last asked for. It changes only with Find events. */
  private readonly asked = signal('');
  protected readonly found = this.client.events(this.asked);
  /** These outlive the results, so the next area starts with the same search. */
  protected readonly filters = signal(emptyFilters());

  constructor() {
    effect((onCleanup) => {
      if (!this.areas.isLoading()) return this.slow.set(false);
      const timer = setTimeout(() => this.slow.set(true), 300);
      onCleanup(() => clearTimeout(timer));
    });
  }

  protected find() {
    if (this.asked() === this.area()) this.found.reload();
    else this.asked.set(this.area());
  }

  // "Try again" leaves the page with the message around it, so move to something that stays.
  protected retryAreas() {
    this.title().nativeElement.focus();
    this.areas.reload();
  }

  protected retryEvents() {
    this.findButton()?.focus();
    this.found.reload();
  }
}
