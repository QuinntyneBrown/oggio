import { Component, DOCUMENT, inject, input, output } from '@angular/core';
import { Button, Icon, Skeleton } from '@oggio/components';

@Component({
  selector: 'og-load-state',
  imports: [Button, Icon, Skeleton],
  template: ` @if (error() && !loading() && forbidden()) {
      <div class="empty">
        <span class="symbol"><og-icon name="wifi-off" /></span>
        <div role="alert">
          <h2>You don’t have permission to see {{ label() }}.</h2>
          <p>Ask an owner to change your role.</p>
        </div>
      </div>
    } @else if (error() && !loading()) {
      <div class="empty">
        <span class="symbol"><og-icon name="wifi-off" /></span>
        <!-- The alert is the words alone, so it doesn't read out the button. -->
        <div role="alert">
          <h2>Couldn’t load {{ label() }}.</h2>
          <p>Check your connection and try again.</p>
        </div>
        <og-button variant="secondary" (activated)="again()">Try again</og-button>
      </div>
    } @else if (loading()) {
      <!-- A busy region holds its message back until it is no longer busy, so this one is not. -->
      <p class="sr-only" role="status">Loading {{ label() }}</p>
      @if (card()) {
        <div class="blank-card" aria-hidden="true">
          <og-skeleton shape="rect" height="56%" width="100%" />
          <span><og-skeleton /><og-skeleton /></span>
        </div>
      } @else {
        <div [class.stack]="!pictures()" aria-hidden="true">
          @for (i of [1, 2, 3, 4, 5, 6]; track i) {
            @if (pictures()) {
              <div class="blank">
                <span class="thumbnail"
                  ><og-skeleton shape="rect" height="100%" width="100%"
                /></span>
                <span><og-skeleton /><og-skeleton /></span>
                <!-- A row's tags and "Add tags" (L2-406). -->
                <span class="tags"><og-skeleton shape="rect" height="100%" width="6rem" /></span>
              </div>
            } @else {
              <og-skeleton shape="row" />
            }
          }
        </div>
      }
    } @else {
      <ng-content />
    }`,
})
export class LoadState {
  readonly loading = input.required<boolean>();
  readonly error = input.required<unknown>();
  readonly label = input('events');
  /** The rows that come have a picture, two lines and a line of tags, so the blank ones do too. */
  readonly pictures = input(false);
  /** One blank card stands in for the Swipe view (L2-407 criterion 7). */
  readonly card = input(false);
  readonly retry = output<void>();
  /** A refused request says so and offers no retry, which cannot help (L2-387). */
  protected forbidden() {
    const error = this.error() as { status?: number; cause?: { status?: number } } | null;
    return (error?.status ?? error?.cause?.status) === 403;
  }
  private readonly document = inject(DOCUMENT);
  /** The button goes while the list loads again, so focus waits on the page heading. */
  protected again() {
    this.document.querySelector<HTMLElement>('h1')?.focus();
    this.retry.emit();
  }
}
