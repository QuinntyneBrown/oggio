import { Component } from '@angular/core';

/**
 * Says that a picture was made with AI, not photographed (L2-367). It is text on a solid chip, so it reads on
 * any picture in both themes. The picture's owner places it in a corner clear of controls and text.
 */
@Component({
  selector: 'og-illustration-label',
  host: { class: 'og-ui' },
  styleUrl: './illustration-label.scss',
  template: `<span class="sr-only">, </span>Illustration`,
})
export class IllustrationLabel {}
