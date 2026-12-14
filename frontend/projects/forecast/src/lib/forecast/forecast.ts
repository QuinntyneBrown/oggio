import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { formatDate } from '@angular/common';
import { OutingsClient, type Day } from '@oggio/api';
import {
  Button,
  ConfidenceMeter,
  confidenceLevel,
  ContainerGridStack,
  DatePicker,
  DayList,
  DayPanel,
  type DayPreview,
  Dialog,
  EventCard,
  Icon,
  InlineMessage,
  ListingSource,
  PageHeading,
  Tabs,
} from '@oggio/components';

function preview(day: Day, index: number): DayPreview {
  const pick = day.picks[0];
  return {
    name: ['Today', 'Tomorrow'][index] ?? formatDate(day.date, 'EEEE', 'en'),
    date: formatDate(day.date, 'EEE d', 'en'),
    pick: pick && [pick.title, pick.venue].filter(Boolean).join(', '),
    note: pick ? undefined : 'Nothing fits yet',
    confidence: confidenceLevel(day.confidence),
    tag: pick?.afterPlan ? 'After ' + pick.afterPlan : undefined,
  };
}

@Component({
  selector: 'og-forecast',
  imports: [
    PageHeading,
    ContainerGridStack,
    DatePicker,
    DayPanel,
    ListingSource,
    Button,
    InlineMessage,
    Tabs,
    EventCard,
    DayList,
    ConfidenceMeter,
    Dialog,
    Icon,
  ],
  styleUrl: './forecast.scss',
  templateUrl: './forecast.html',
})
export class Forecast {
  protected readonly ranges = [{ label: 'Next 7 days' }, { label: 'Next 30 days' }];
  protected readonly range = signal(0);
  protected readonly count = computed(() => (this.range() === 0 ? 7 : 30));
  protected readonly days = inject(OutingsClient).forecast(this.count);
  protected readonly week = computed(() => this.days.value()?.map(preview) ?? []);
  protected readonly empty = computed(() => this.week().every((day) => !day.pick));
  protected readonly month = computed(() =>
    (this.days.hasValue() ? this.days.value() : []).map((day) => {
      const date = formatDate(day.date, 'EEEE d MMMM', 'en');
      const confidence = confidenceLevel(day.confidence);
      return {
        date: day.date,
        label: date + ': ' + day.confidence,
        confidence,
        preview: { date, confidence, pick: day.picks[0]?.title },
        picks: day.picks,
      };
    }),
  );
  protected readonly selected = linkedSignal(() => this.month()[0]?.date ?? '');
  protected readonly detail = computed(() => this.month().find((d) => d.date === this.selected()));
  protected readonly period = computed(() => {
    const days = this.month();
    if (!days.length) return '';
    return [days[0], days[days.length - 1]]
      .map((day) => formatDate(day.date, 'd MMMM', 'en'))
      .join(' to ');
  });
  protected readonly explaining = signal(false);
}
