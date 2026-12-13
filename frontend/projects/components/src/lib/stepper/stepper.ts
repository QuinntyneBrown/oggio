import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  styleUrl: './stepper.scss',
  selector: 'og-stepper',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './stepper.html',
})
export class Stepper {
  readonly label = input('Setup');
  readonly steps = input.required<readonly string[]>();
  readonly current = input(0);
  readonly vertical = input(false);
}
