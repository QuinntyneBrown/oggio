import { Component, input, output } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  styleUrl: './danger-link.scss',
  selector: 'og-danger-link',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './danger-link.html',
})
export class DangerLink {
  readonly disabled = input(false);
  readonly activated = output<void>();
}
