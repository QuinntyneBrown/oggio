import { Component, input } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';

@Component({
  selector: 'og-card',
  host: { class: 'og-ui' },
  imports: [NgTemplateOutlet],
  templateUrl: './card.html',
})
export class Card {
  readonly href = input('');
  readonly selected = input(false);
  readonly flush = input(false);
}
