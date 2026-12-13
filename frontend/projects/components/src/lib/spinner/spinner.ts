import { Component, input } from '@angular/core';

@Component({
  styleUrl: './spinner.scss',
  selector: 'og-spinner',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './spinner.html',
})
export class Spinner {
  readonly large = input(false);
  readonly label = input('Loading');
}
