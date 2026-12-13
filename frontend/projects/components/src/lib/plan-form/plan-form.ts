import { Component, input, output } from '@angular/core';
import { model } from '@angular/core';
import { form, FormField } from '@angular/forms/signals';
import type { Commitment } from '@oggio/api';
import { Button } from '../button/button';
import { weekdays } from './weekdays';
@Component({
  selector: 'og-plan-form',
  imports: [Button, FormField],
  styleUrl: './plan-form.scss',
  templateUrl: './plan-form.html',
})
export class PlanForm {
  readonly value = model.required<Commitment>();
  readonly names = input.required<string[]>();
  readonly busy = input(false);
  readonly submitted = output<void>();
  protected readonly fields = form(this.value);
  protected readonly days = weekdays;
}
