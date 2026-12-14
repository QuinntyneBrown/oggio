import { Component, computed, inject, signal } from '@angular/core';
import { DatePipe, formatDate } from '@angular/common';
import { OutingsClient, type Day } from '@oggio/api';
import {
  Accordion,
  Button,
  ConfidenceMeter,
  confidenceLevel,
  DayList,
  type DayPreview,
  Dialog,
  EventCard,
  Icon,
  InlineMessage,
  PageHeading,
  Tabs,
} from '@oggio/components';

function preview(day: Day, index: number): DayPreview {
  const pick = day.picks[0];
  return {
    name: ['Today', 'Tomorrow'][index] ?? formatDate(day.date, 'EEEE', 'en'),
    date: formatDate(day.date, 'EEE d', 'en'),
    pick: pick && [pick.title, pick.venue].filter(Boolean).join(', '),
    note: !pick ? 'Nothing fits yet' : pick.sample ? 'Sample' : undefined,
    confidence: confidenceLevel(day.confidence),
    tag: pick?.afterPlan ? 'After ' + pick.afterPlan : undefined,
  };
}

@Component({
  selector: 'og-forecast',
  imports: [
    PageHeading,
    DatePipe,
    Accordion,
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
  protected readonly confidenceLevel = confidenceLevel;
  protected readonly explaining = signal(false);
}
