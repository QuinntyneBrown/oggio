import { Component } from '@angular/core';
import { inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { OutingsClient } from '@oggio/api';
import { PageHeading, EventCard, Chip } from '@oggio/components';
@Component({
  selector: 'og-forecast',
  imports: [PageHeading, DatePipe, Chip, EventCard],
  styleUrl: './forecast.scss',
  templateUrl: './forecast.html',
})
export class Forecast {
  protected readonly count = signal<7 | 30>(7);
  protected readonly days = inject(OutingsClient).forecast(this.count);
}
