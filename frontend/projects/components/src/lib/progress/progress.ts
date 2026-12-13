import { ProgressBar } from '../progress-bar/progress-bar';
import { Component, input } from '@angular/core';

@Component({
  styleUrl: './progress.scss',
  selector: 'og-progress',
  imports: [ProgressBar],

  templateUrl: './progress.html',
})
export class Progress {
  readonly percent = input.required<number>();
}
