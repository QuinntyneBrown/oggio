import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Icon } from '@oggio/components';
import type { Source } from './jobs-api';

const order = ['Failed', 'Degraded', 'Stale', 'Empty', 'Never run', 'Awaiting approval'];
const words: Record<string, string> = {
  Failed: 'The last read failed',
  Degraded: 'Some events were left out',
  Stale: 'No new data for two days',
  Empty: 'Read, but it had no events',
  'Never run': 'Not read yet',
  'Awaiting approval': 'Awaiting approval',
};
const shown = 5;

/** The sources a person should look at: failures, then the doubtful, then those to approve (L2-353). */
@Component({
  selector: 'og-source-attention',
  imports: [Icon, RouterLink],
  template: `
    <section aria-labelledby="attention">
      <h2 id="attention">Needs attention</h2>
      <ul>
        @for (s of first(); track s.id) {
          <li>
            @switch (s.status) {
              @case ('Failed') {
                <og-icon name="alert-circle" class="failed" />
              }
              @case ('Awaiting approval') {
                <og-icon name="shield" />
              }
              @default {
                <og-icon name="alert-triangle" class="check" />
              }
            }
            <div class="words">
              <a [routerLink]="['/jobs/sources', s.id]">{{ s.name }}</a>
              <p>{{ reason(s) }}</p>
              @if (failures(s); as n) {
                <p class="count">{{ n }} {{ n === 1 ? 'run' : 'runs in a row' }}</p>
              }
            </div>
            @if (s.status === 'Awaiting approval') {
              @if (owner()) {
                <a class="action review" [routerLink]="edit(s)"
                  >Review<span class="sr-only"> {{ s.name }}</span></a
                >
              } @else {
                <span class="count">Owner to review</span>
              }
            } @else if (owner() && s['enabled']) {
              <button type="button" class="action" (click)="retry.emit(s.id)">
                <og-icon name="rotate-ccw" />Retry<span class="sr-only"> {{ s.name }}</span>
              </button>
            }
          </li>
        } @empty {
          <li>Nothing right now. Failed runs and new sources show up here.</li>
        }
      </ul>
      @if (problems().length > first().length) {
        <button type="button" class="all" (click)="all.emit()">
          See all {{ problems().length }}
        </button>
      }
    </section>
  `,
  styleUrl: './source-attention.scss',
})
export class SourceAttention {
  readonly problems = input.required<Source[]>();
  readonly owner = input.required<boolean>();
  readonly retry = output<string>();
  readonly all = output<void>();
  protected readonly first = computed(() =>
    [...this.problems()]
      .sort(
        (a, b) =>
          order.indexOf(a.status) - order.indexOf(b.status) || this.failures(b) - this.failures(a),
      )
      .slice(0, shown),
  );
  protected failures(source: Source) {
    return Number(source['failures'] ?? 0);
  }
  protected reason(source: Source) {
    return source['reason'] ?? words[source.status];
  }
  /** Only a source someone added here has a form to approve it on. */
  protected edit(source: Source) {
    return ['/jobs/sources', source.id, ...(source['managed'] ? ['edit'] : [])];
  }
}
