import { Component, input, output } from '@angular/core';
import { Alert, Button, Skeleton } from '@oggio/components';

@Component({
  selector: 'og-load-state',
  imports: [Alert, Button, Skeleton],
  template: ` @if (error()) {
      <og-alert tone="danger"
        >Couldn’t load {{ label() }}.
        <og-button variant="link" (activated)="retry.emit()">Try again</og-button></og-alert
      >
    } @else if (loading()) {
      <div class="stack" role="status" aria-busy="true">
        <span class="sr-only">Loading {{ label() }}</span>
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
}
