import { Button } from '../button/button';
import {
  Component,
  computed,
  input,
  model,
  viewChild,
  ElementRef,
  afterRenderEffect,
  signal,
} from '@angular/core';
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
  /** A confirmation normally waits for an answer. One that changes nothing on leaving may close. */
  readonly backdropCloses = input(false);
  /** The id of the line that describes what is being asked. */
  readonly describedby = input('');
  /** What is announced while the dialog is busy. */
  readonly busyStatus = input('Please wait…');
  readonly stacked = input(false);
  /** Fills the height of the right edge, for one item of the list behind it. */
  readonly drawer = input(false);
  /** Fills the window, for work that needs a page of its own but returns to the one behind it. */
  readonly full = input(false);
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  /** A question is always small. */
  protected readonly panel = computed(() => (this.confirmation() ? 'sm' : this.size()));
  readonly heading = input.required<string>();
  protected readonly id = uniqueId();
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  private readonly body = viewChild.required<ElementRef<HTMLElement>>('body');
  /**
   * Text alone is too tall for the dialog, such as under zoom. The body then takes focus, or the
   * keyboard could not scroll it. A body with its own controls scrolls as they take focus.
   */
  protected readonly scrolls = signal(false);
  /**
   * Showing, as far as this component has asked for. The browser reports a close in a later
   * task, so a report about an earlier close must not cancel a new request to open.
   */
  private shown = false;
  /** What had focus most recently inside the dialog. */
  private last?: HTMLElement;
  constructor() {
    afterRenderEffect(() => {
      const d = this.dialog().nativeElement;
      this.shown = this.open();
      if (this.shown) {
        if (!d.open) {
          d.showModal();
          // A control marked for it takes the first focus, such as Cancel before a risky action or the one field of a form.
          d.querySelector<HTMLElement>('[data-autofocus] :is(button, input)')?.focus();
        }
      } else if (d.open) d.close();
    });
    afterRenderEffect((cleanup) => {
      if (!this.open() || typeof ResizeObserver === 'undefined') return;
      const body = this.body().nativeElement;
      const watch = new ResizeObserver(() =>
        this.scrolls.set(
          body.scrollHeight > body.clientHeight + 1 &&
            !body.querySelector('a[href], button, input, select, textarea, [tabindex="0"]'),
        ),
      );
      watch.observe(body);
      cleanup(() => watch.disconnect());
    });
    // A busy dialog disables the button that was used. Give it focus again if the work fails.
    afterRenderEffect(() => {
      const d = this.dialog().nativeElement;
      if (this.busy() || !this.open()) return;
      const active = document.activeElement;
      if (!d.contains(active) || active!.matches('.dialog__edge')) this.last?.focus();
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
    const d = this.dialog().nativeElement;
    if (!this.shown || d.open) return;
    // A second Escape closes a dialog whatever the page says, in browsers without `closedby`.
    if (this.busy()) return d.showModal();
    this.shown = false;
    this.open.set(false);
  }
  protected remember(e: FocusEvent) {
    const target = e.target as HTMLElement;
    if (!target.classList.contains('dialog__edge')) this.last = target;
  }
  /**
   * The browser keeps focus off the page behind, but lets Tab leave a dialog for its own
   * controls. Continue from the other end instead. Opening also lands on the first edge.
   */
  protected wrap(e: FocusEvent, edge: 'start' | 'end') {
    const dialog = this.dialog().nativeElement;
    const back = edge === 'start' && dialog.contains(e.relatedTarget as Node | null);
    const stops = Array.from(
      dialog.querySelectorAll<HTMLElement>(
        'a[href], button, input, select, textarea, [tabindex="0"]:not(.dialog__edge)',
      ),
    ).filter((stop) => stop.checkVisibility() && !stop.matches(':disabled'));
    for (const stop of back ? stops.reverse() : stops) {
      stop.focus();
      if (document.activeElement === stop) return;
    }
  }
  protected backdrop(e: MouseEvent) {
    if (e.target !== e.currentTarget || this.busy()) return;
    if (!this.confirmation() || this.backdropCloses()) this.open.set(false);
  }
}
