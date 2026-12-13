import { Component, input, output } from '@angular/core';

@Component({
  selector: 'og-chip',
  imports: [],
  styleUrl: './chip.scss',
  templateUrl: './chip.html',
})
export class Chip {
  readonly selected = input(false);
  readonly toggled = output<void>();
}
