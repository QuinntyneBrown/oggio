import { Button } from '../button/button';
import { Component, input, model, viewChild, ElementRef, afterRenderEffect } from '@angular/core';
import { Icon } from '../icon/icon';
import { uniqueId } from '../unique-id';
@Component({
  styleUrl: './dialog.scss',
  selector: 'og-dialog',
  host: { class: 'og-ui' },
  imports: [Button, Icon],
  templateUrl: './dialog.html',
})
export class Dialog {
  readonly open = model(false);
  readonly busy = input(false);
  readonly confirmation = input(false);
  readonly stacked = input(false);
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  readonly heading = input.required<string>();
  protected readonly id = uniqueId();
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  constructor() {
    afterRenderEffect(() => {
      const d = this.dialog().nativeElement;
      if (this.open()) {
        if (!d.open) d.showModal();
      } else if (d.open) d.close();
    });
  }
  protected sync() {
    if (!this.dialog().nativeElement.open) this.open.set(false);
  }
  protected backdrop(e: MouseEvent) {
    if (e.target === e.currentTarget && !this.confirmation() && !this.busy()) this.open.set(false);
  }
}
