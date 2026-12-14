import { Component } from '@angular/core';
import { inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { OutingsClient } from '@oggio/api';
import {
  PageHeading,
  EventCard,
  Accordion,
  Button,
  InlineMessage,
  ChipGroup,
  Icon,
} from '@oggio/components';
@Component({
  selector: 'og-forecast',
  imports: [PageHeading, DatePipe, Accordion, Button, InlineMessage, ChipGroup, EventCard, Icon],
  styleUrl: './forecast.scss',
  templateUrl: './forecast.html',
})
export class Forecast {
  protected readonly ranges = [
    { label: '7 days', value: '7' },
    { label: '30 days', value: '30' },
  ];
  protected readonly count = signal<7 | 30>(7);
  protected readonly days = inject(OutingsClient).forecast(this.count);
}
