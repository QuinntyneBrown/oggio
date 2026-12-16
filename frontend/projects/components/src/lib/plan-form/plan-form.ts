import { Component, computed, ElementRef, input, model, output, viewChild } from '@angular/core';
import { form, FormField, maxLength } from '@angular/forms/signals';
import type { Commitment } from '@oggio/api';
import { Button } from '../button/button';
import { Icon } from '../icon/icon';
import { Alert } from '../alert/alert';
import { weekdays } from './weekdays';

@Component({
  selector: 'og-plan-form',
  host: { class: 'og-ui' },
  imports: [Alert, Button, FormField, Icon],
  styleUrl: './plan-form.scss',
  templateUrl: './plan-form.html',
})
export class PlanForm {
  readonly value = model.required<Commitment>();
  readonly names = input.required<string[]>();
  readonly busy = input(false);
  readonly saving = input(false);
  readonly inline = input(false);
  readonly savedName = input('');
  readonly atLimit = input(false);
  readonly cancelled = output<void>();
  readonly error = input('');
  readonly submitted = output<void>();
  readonly remove = output<void>();

  private readonly activity = viewChild.required<ElementRef<HTMLInputElement>>('activity');
  private readonly removeButton = viewChild<Button>('removeButton');

  reset(plan: Commitment) {
    this.fields().reset(plan);
  }

  focusActivity() {
    this.activity().nativeElement.focus();
  }

  focusRemove() {
    this.removeButton()?.focus();
  }

  protected readonly fields = form(this.value, (plan) => {
    maxLength(plan.name, 60);
    maxLength(plan.where, 80);
  });
  protected readonly days = weekdays;
  protected readonly people = computed(() => [...new Set([...this.names(), 'Everyone'])]);
  // Mark only what the person can correct. Other failures belong to the whole form.
  protected readonly invalidName = computed(() =>
    this.error() && !this.value().name.trim() ? true : null,
  );
  protected readonly invalidTime = computed(() => {
    const { start, end } = this.value();
    return this.error() && (!start || !end || start >= end) ? true : null;
  });
}
