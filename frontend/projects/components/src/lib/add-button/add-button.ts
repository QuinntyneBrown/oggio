import { Component, ElementRef, input, output, viewChild } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  styleUrl: './add-button.scss',
  selector: 'og-add-button',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './add-button.html',
})
export class AddButton {
  readonly disabled = input(false);
  readonly activated = output<void>();
  private readonly native = viewChild.required<ElementRef<HTMLButtonElement>>('native');

  focus() {
    this.native().nativeElement.focus();
  }
}
