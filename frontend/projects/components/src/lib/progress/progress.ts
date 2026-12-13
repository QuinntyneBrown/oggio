import { Component, input } from '@angular/core';

@Component({
  selector: 'og-progress',
  imports: [],
  styleUrl: './progress.scss',
  templateUrl: './progress.html',
})
export class Progress {
  readonly percent = input.required<number>();
}
