import { Component, computed, input } from '@angular/core';
import type { EventFit } from '@oggio/api';
import { BrandMark, Icon, Link, ScoreBadge, scoreVerdict } from '@oggio/components';

/**
 * The boxes beside an event's detail: the invitation for a visitor or why it fits for a household,
 * the Oggio score, and the organiser. Each shows only when there is something to say (L2-294, L2-296).
 */
@Component({
  selector: 'og-event-panels',
  host: { class: 'og-ui' },
  imports: [BrandMark, Icon, Link, ScoreBadge],
  styleUrl: './event-panels.scss',
  templateUrl: './event-panels.html',
})
export class EventPanels {
  /** No detail sections sit beside the panels, so they stand side by side. */
  readonly solo = input(false);
  readonly visitor = input(true);
  readonly fit = input<EventFit>();
  readonly score = input<{ number: number; sources: number }>();
  readonly organiser = input('');
  readonly listing = input('');
  readonly host = input('');
  protected readonly verdict = computed(() => scoreVerdict(this.score()?.number ?? null));
  protected readonly travel = computed(() => {
    const fit = this.fit();
    return fit ? `${fit.minutes} min ${fit.mode === 'walk' ? 'walk' : 'drive'} from home` : '';
  });
}
