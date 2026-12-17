import { Component, input } from '@angular/core';

@Component({
  styleUrl: './divider.scss',
  selector: 'og-divider',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './divider.html',
})
export class Divider {
  readonly label = input('');
  /** Stand between two controls that sit side by side from MD, where the word needs no lines. */
  readonly split = input(false);
}
