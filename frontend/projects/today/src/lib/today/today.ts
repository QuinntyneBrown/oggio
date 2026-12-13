import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FAMILY, OutingsClient, type Pick } from '@oggio/api';
import { EventCard, Landscape, Wordmark } from '@oggio/components';
import { REASONS } from '../reasons';
@Component({
  selector: 'og-today',
  imports: [EventCard, Landscape, RouterLink, Wordmark],
  styleUrl: './today.scss',
  templateUrl: './today.html',
})
export class Today {
  protected readonly day = inject(OutingsClient).today();
  private readonly household = inject(FAMILY).state;
  protected readonly name = computed(() => this.answer('name'));
  protected readonly date = computed(() => {
    // The API date is already local to the household. Never shift it into the browser's zone.
    const date = this.day.hasValue() ? this.day.value().date : undefined;
    const timeZone = date ? 'UTC' : this.answer('location', 2);
    return new Intl.DateTimeFormat('en-GB', {
      weekday: 'long',
      day: 'numeric',
      month: 'long',
      timeZone,
    }).format(date ? Date.parse(date) : Date.now());
  });
  private answer(key: string, index = 0) {
    return this.household()?.steps.find((step) => step.key === key)?.values?.[index];
  }
  protected readonly reasons = inject(REASONS);
  protected readonly busy = signal(false);
  protected readonly revised = signal(new Map<Pick, Pick>());
  protected readonly message = signal('');
  protected async rephrase(item: Pick) {
    this.busy.set(true);
    this.message.set('');
    try {
      const reason = await this.reasons.explain(item);
      if (reason === item.reason) this.message.set('Local wording is unavailable.');
      this.revised.update((old) => new Map(old).set(item, { ...item, reason }));
    } catch {
      this.message.set('Local wording is unavailable.');
      this.revised.update((old) => new Map(old).set(item, item));
    } finally {
      this.busy.set(false);
    }
  }
}
