import { Component, input } from '@angular/core';

@Component({
  selector: 'og-skip-link',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './skip-link.html',
})
export class SkipLink {
  readonly label = input('Skip to content');
  readonly target = input('main');
}
