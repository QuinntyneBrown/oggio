import { Component, DOCUMENT, inject, input, output } from '@angular/core';
import { Alert, Button, Skeleton } from '@oggio/components';

@Component({
  selector: 'og-load-state',
  imports: [Alert, Button, Skeleton],
  template: ` @if (error() && !loading()) {
      <og-alert tone="danger"
        >Couldn’t load {{ label() }}.
        <og-button variant="link" (activated)="again()">Try again</og-button></og-alert
      >
    } @else if (loading()) {
      <!-- A busy region holds its message back until it is no longer busy, so this one is not. -->
      <p class="sr-only" role="status">Loading {{ label() }}</p>
      <div class="stack" aria-hidden="true">
        @for (i of [1, 2, 3, 4, 5, 6]; track i) {
          <og-skeleton shape="row" />
        }
      </div>
    } @else {
      <ng-content />
    }`,
})
export class LoadState {
  readonly loading = input.required<boolean>();
  readonly error = input.required<unknown>();
  readonly label = input('events');
  readonly retry = output<void>();
  private readonly document = inject(DOCUMENT);
  /** The button goes while the list loads again, so focus waits on the page heading. */
  protected again() {
    this.document.querySelector<HTMLElement>('h1')?.focus();
    this.retry.emit();
  }
}
