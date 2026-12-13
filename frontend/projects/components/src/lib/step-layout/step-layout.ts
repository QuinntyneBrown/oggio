import { Component, input, output } from '@angular/core';
import { Progress } from '../progress/progress';
@Component({
  selector: 'og-step-layout',
  imports: [Progress],
  styleUrl: './step-layout.scss',
  templateUrl: './step-layout.html',
})
export class StepLayout {
  readonly question = input.required<string>();
  readonly percent = input.required<number>();
  readonly back = input(false);
  readonly previous = output<void>();
}
