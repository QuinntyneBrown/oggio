import { Component, input } from '@angular/core';

@Component({
  selector: 'og-divider',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './divider.html',
})
export class Divider {
  readonly label = input('');
}
