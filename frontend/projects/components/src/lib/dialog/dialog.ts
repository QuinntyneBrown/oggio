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
  /**
   * Showing, as far as this component has asked for. The browser reports a close in a later
   * task, so a report about an earlier close must not cancel a new request to open.
   */
  private shown = false;
  constructor() {
    afterRenderEffect(() => {
      const d = this.dialog().nativeElement;
      this.shown = this.open();
      if (this.shown) {
        if (!d.open) d.showModal();
      } else if (d.open) d.close();
    });
  }
  /**
   * Escape would close the dialog at once, before the view that opened it has heard. Asking
   * again in that gap would leave the two disagreeing, and the dialog could not open again.
   * Keep it up, with the page behind it out of reach, until the new state is applied.
   */
  protected cancel(e: Event) {
    e.preventDefault();
    if (!this.busy()) this.open.set(false);
  }
  protected sync() {
    if (!this.shown || this.dialog().nativeElement.open) return;
    this.shown = false;
    this.open.set(false);
  }
  protected backdrop(e: MouseEvent) {
    if (e.target === e.currentTarget && !this.confirmation() && !this.busy()) this.open.set(false);
  }
}
