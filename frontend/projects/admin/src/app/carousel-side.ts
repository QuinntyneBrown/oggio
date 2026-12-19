import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input, output } from '@angular/core';
import { Alert, Button, Icon, ScoreBadge } from '@oggio/components';
import { itemPills } from './carousel-mix-order';
import type { CarouselDetail, CarouselItem, PickedEvent } from './carousels-api';
import { editedWhen } from './collection-words';

/** What stands beside the form: the carousel with real cards, and who changed it (L2-144 criterion 6, L2-150). */
@Component({
  selector: 'og-carousel-side',
  imports: [Alert, Button, Icon, NgTemplateOutlet, ScoreBadge],
  styleUrl: './carousel-side.scss',
  template: `
    <section aria-labelledby="preview-title" class="preview">
      <div class="head">
        <h2 id="preview-title">As families see it</h2>
        @if (sample()) {
          <span class="flag">{{ sample() }}</span>
        }
      </div>
      <h3>{{ title() }}</h3>
      @if (note()) {
        <p class="note">{{ note() }}</p>
      }
      @if (items(); as mixed) {
        @if (mixed.length) {
          <ul class="cards" [class.wide]="wide()" aria-label="Preview cards" tabindex="0">
            @for (item of mixed; track item.kind + item.id) {
              <li>
                @if (item.event; as event) {
                  <ng-container
                    [ngTemplateOutlet]="eventCard"
                    [ngTemplateOutletContext]="{ $implicit: event }"
                  />
                } @else {
                  <span class="art">
                    @if (item.picture) {
                      <img [src]="item.picture" alt="" loading="lazy" />
                    } @else {
                      <og-icon name="image-off" />
                    }
                    <span class="label">{{ pills[item.kind] }}</span>
                  </span>
                  <strong>{{ item.title }}</strong>
                  <span class="meta">{{ item.line }}</span>
                }
              </li>
            }
          </ul>
        }
      } @else if (cards().length) {
        <ul class="cards" [class.wide]="wide()" aria-label="Preview events" tabindex="0">
          @for (item of cards(); track item.id) {
            <li>
              <ng-container
                [ngTemplateOutlet]="eventCard"
                [ngTemplateOutletContext]="{ $implicit: item }"
              />
            </li>
          }
        </ul>
      }
      <ng-template #eventCard let-item>
        <span class="art">
          @if (item.photo) {
            <img [src]="item.photo" alt="" loading="lazy" />
          } @else {
            <og-icon name="image-off" />
          }
          @if (item.cost === 'Free') {
            <span class="label">Free</span>
          }
          <og-score-badge class="label score" size="sm" [score]="item.score" />
        </span>
        <span class="meta">{{ item.day }} · {{ item.time }}</span>
        <strong>{{ item.title }}</strong>
        <span class="meta">{{ item.venue + (item.cost === 'Free' ? '' : ' · ' + item.cost) }}</span>
      </ng-template>
      @if (failed()) {
        <og-alert tone="danger"
          >Couldn’t load the preview.
          <og-button actions variant="link" (activated)="retry.emit()">Retry preview</og-button>
        </og-alert>
      } @else {
        <p class="caption">{{ caption() }}</p>
      }
    </section>
    @if (lines().length) {
      <section class="history" aria-labelledby="history-title">
        <h2 id="history-title">History</h2>
        <ul>
          @for (line of lines(); track $index) {
            <li>
              <strong>{{ line.actor }} {{ line.words }}</strong> · {{ line.when }}
            </li>
          }
        </ul>
      </section>
    }
  `,
})
export class CarouselSide {
  protected readonly pills = itemPills;
  readonly title = input.required<string>();
  readonly note = input.required<string>();
  readonly wide = input.required<boolean>();
  readonly cards = input.required<readonly PickedEvent[]>();
  /** The cards of a carousel from tags or from a query, in family order, with each event's own card. */
  readonly items = input<readonly SideCard[] | null>(null);
  readonly caption = input.required<string>();
  /** Whose carousel it is, when it is not simply the chosen events. */
  readonly sample = input('');
  readonly failed = input(false);
  readonly retry = output<void>();
  readonly history = input<CarouselDetail['history']>([]);
  protected readonly lines = computed(() =>
    this.history().map(({ actor, summary, at }) => ({
      actor,
      words: historyWords(summary),
      when: editedWhen(at),
    })),
  );
}

/** A card of a carousel from tags or from a query. An event has its own card. */
export interface SideCard extends CarouselItem {
  event?: PickedEvent;
}

const whole: Record<string, string> = {
  'Draft created': 'created it',
  'Draft saved': 'saved it',
  Published: 'published it',
  Paused: 'paused it',
  Restored: 'restored it',
  'Started from an AI suggestion': 'started it from an AI suggestion',
};
const fields: Record<string, string> = {
  Combine: 'the way of combining',
  'Show up to': 'the number of events',
  Tags: 'the tags',
  Match: 'the match',
  Query: 'the query',
  Show: 'what it shows',
};

/** A stored summary read after a person's name: "created it", "changed the title and added 1 event". */
export function historyWords(summary: string) {
  if (whole[summary]) return whole[summary];
  if (summary.startsWith('Moved to')) return 'moved it' + summary.slice(5);
  const changed: string[] = [];
  const events: string[] = [];
  for (const part of summary.split(', ')) {
    const [, count, done] = /^(\d+ events?) (added|removed)$/.exec(part) ?? [];
    if (done) events.push(`${done} ${count}`);
    else changed.push(fields[part] ?? 'the ' + part.toLowerCase());
  }
  const list = new Intl.ListFormat('en-CA');
  return list.format([...(changed.length ? ['changed ' + list.format(changed)] : []), ...events]);
}
