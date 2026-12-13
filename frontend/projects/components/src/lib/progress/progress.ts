import { ProgressBar } from '../progress-bar/progress-bar';
import { Component, input } from '@angular/core';

@Component({
  selector: 'og-progress',
  imports: [ProgressBar],
  styles: ':host { display: block; }',
  templateUrl: './progress.html',
})
export class Progress {
  readonly percent = input.required<number>();
}
