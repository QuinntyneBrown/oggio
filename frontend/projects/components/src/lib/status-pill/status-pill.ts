import { Component, ElementRef, input, viewChild } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  styleUrl: './status-pill.scss',
  selector: 'og-status-pill',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './status-pill.html',
})
export class StatusPill {
  /** False when focus moves here, so it is read once and not twice. */
  readonly live = input(true);
  private readonly native = viewChild.required<ElementRef<HTMLElement>>('native');

  focus() {
    this.native().nativeElement.focus();
  }
}
