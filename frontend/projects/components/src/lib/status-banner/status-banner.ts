import { Component, computed, input } from '@angular/core';
import { Icon } from '../icon/icon';

/** One line above an event that says it is sold out, cancelled or finished, and what comes next. */
@Component({
  selector: 'og-status-banner',
  host: { class: 'og-ui' },
  imports: [Icon],
  styleUrl: './status-banner.scss',
  template: `<p class="status-banner" [class]="'status-banner--' + tone()" role="status">
    <span class="status-banner__icon"><og-icon [name]="icon()" /></span>
    <span
      ><strong>{{ heading() }}</strong
      >&ngsp;<ng-content
    /></span>
  </p>`,
})
export class StatusBanner {
  readonly tone = input<'sold' | 'cancelled' | 'past'>('past');
  /** The status, as a short sentence. What comes next is projected after it. */
  readonly heading = input.required<string>();
  protected readonly icon = computed(
    () => (({ sold: 'alert-triangle', cancelled: 'ban', past: 'clock' }) as const)[this.tone()],
  );
}
