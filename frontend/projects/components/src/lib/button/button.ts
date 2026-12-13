import { Component, input, output } from '@angular/core';

@Component({
  selector: 'og-button',
  imports: [],
  styleUrl: './button.scss',
  templateUrl: './button.html',
})
export class Button {
  readonly disabled = input(false);
  readonly submit = input(false);
  readonly activated = output<void>();
}
