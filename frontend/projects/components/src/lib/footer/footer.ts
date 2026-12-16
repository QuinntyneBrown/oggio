import { Component, DestroyRef, DOCUMENT, inject, input, output, signal } from '@angular/core';
import { Button } from '../button/button';

@Component({
  styleUrl: './footer.scss',
  selector: 'og-footer',
  host: { class: 'og-ui', '[class.og-footer--cramped]': 'cramped()' },
  imports: [Button],
  templateUrl: './footer.html',
})
export class Footer {
  readonly onboarding = input(false);
  readonly primary = input('Continue');
  readonly submit = input(false);
  readonly skip = input('');
  readonly disabled = input(false);
  readonly busy = input(false);
  /** Shown on the primary action and announced while saving the group. */
  readonly busyMessage = input('Saving…');
  readonly continued = output<void>();
  readonly skipped = output<void>();
  /**
   * Too little height to pin the bar and still show the answer above it: the
   * on-screen keyboard is open, or the phone is on its side. The bar then
   * follows the content instead of covering the field being typed in.
   */
  protected readonly cramped = signal(false);
  constructor() {
    const view = inject(DOCUMENT).defaultView?.visualViewport;
    if (!view) return;
    const measure = () => this.cramped.set(view.height < 480);
    measure();
    view.addEventListener('resize', measure);
    inject(DestroyRef).onDestroy(() => view.removeEventListener('resize', measure));
  }
}
