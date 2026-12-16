import { Component, computed, inject, signal, viewChild } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { disabled, form, required } from '@angular/forms/signals';
import { FAMILY, HouseholdRecordsClient } from '@oggio/api';
import { Button, DatePicker, FormField } from '@oggio/components';

@Component({
  imports: [Button, DatePicker, FormField],
  host: { class: 'og-ui' },
  selector: 'og-sitter-date',
  styleUrl: './sitter-date.scss',
  templateUrl: './sitter-date.html',
})
export class SitterDate {
  private readonly family = inject(FAMILY);
  private readonly records = inject(HouseholdRecordsClient);
  private readonly picker = viewChild.required(DatePicker);
  protected readonly date = signal('');
  protected readonly state = signal<'idle' | 'invalid' | 'pending' | 'failed' | 'done'>('idle');
  protected readonly field = form(this.date, (path) => {
    required(path);
    disabled(path, () => this.state() === 'pending');
  });
  protected readonly today = signal(this.homeDate());
  protected readonly first = computed(() => {
    const date = new Date(this.today() + 'T00:00:00Z');
    date.setUTCDate(date.getUTCDate() - 59);
    return date.toISOString().slice(0, 10);
  });

  private homeDate() {
    const timeZone = this.family.state()?.steps.find((s) => s.key === 'location')?.values?.[2];
    return new Intl.DateTimeFormat('sv-SE', { timeZone }).format(new Date());
  }

  protected refresh() {
    this.today.set(this.homeDate());
  }

  protected async record() {
    if (this.state() === 'pending') return;
    this.refresh();
    const date = this.date();
    if (this.field().invalid() || date < this.first() || date > this.today()) {
      this.state.set('invalid');
      this.picker().focus();
      return;
    }
    this.state.set('pending');
    try {
      await this.records.record({ date });
      this.date.set('');
      this.state.set('done');
    } catch (error) {
      this.state.set(
        error instanceof HttpErrorResponse && error.status === 400 ? 'invalid' : 'failed',
      );
    }
  }
}
