import { Component, input, model } from '@angular/core';

@Component({
  selector: 'og-accordion',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './accordion.html',
})
export class Accordion {
  readonly expanded = model(false);
  readonly heading = input.required<string>();
  readonly group = input('');
}
