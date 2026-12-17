import {
  afterNextRender,
  Component,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Button } from '../button/button';
import { Icon } from '../icon/icon';
import { Spinner } from '../spinner/spinner';
import { uniqueId } from '../unique-id';

/** What became of the address: nothing yet, or how it went. */
export type SignupState = 'form' | 'sending' | 'sent' | 'invalid' | 'failed';

/** Email updates for one collection, in place on its page (L2-335). Whoever holds it checks and sends the address. */
@Component({
  selector: 'og-signup-box',
  imports: [Button, Icon, Spinner],
  host: { class: 'og-ui' },
  styleUrl: './signup-box.scss',
  templateUrl: './signup-box.html',
})
export class SignupBox {
  readonly heading = input.required<string>();
  readonly text = input('');
  /** The collection's name. */
  readonly name = input.required<string>();
  /** How often updates go: "Every Thursday", and the same inside a sentence. */
  readonly often = input.required<string>();
  readonly inside = input.required<string>();
  readonly state = input<SignupState>('form');
  /** Where the family app is, for a page on another host: `https://oggio.ca`. */
  readonly site = input('');
  readonly signUp = output<string>();

  protected readonly id = uniqueId();
  protected readonly email = signal('');
  private readonly presses = signal(0);
  private readonly box = viewChild.required<ElementRef<HTMLElement>>('box');
  private readonly field = viewChild<ElementRef<HTMLInputElement>>('field');
  private readonly title = viewChild.required<ElementRef<HTMLElement>>('title');

  constructor() {
    const injector = inject(Injector);
    // The form goes away, so the outcome takes the focus. An address to correct gets it back.
    effect(() => {
      this.presses();
      const state = this.state();
      if (state === 'sent' || state === 'invalid')
        afterNextRender(
          () => (state === 'sent' ? this.title() : this.field())?.nativeElement.focus(),
          { injector },
        );
    });
  }

  /** Brings the box into view and puts the caret in its field. */
  focus() {
    const still = matchMedia('(prefers-reduced-motion: reduce)').matches;
    this.box().nativeElement.scrollIntoView({ behavior: still ? 'auto' : 'smooth' });
    (this.field() ?? this.title()).nativeElement.focus({ preventScroll: true });
  }

  protected submit(event: Event) {
    event.preventDefault();
    if (this.state() === 'sending') return;
    this.presses.update((count) => count + 1);
    this.signUp.emit(this.email().trim());
  }
}
