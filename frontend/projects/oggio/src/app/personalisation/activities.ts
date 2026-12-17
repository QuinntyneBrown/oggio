import { Component, input, output } from '@angular/core';
import { ACTIVITY_HINTS, type Activity, type Level, type Personalisation } from '@oggio/api';
import { Icon } from '@oggio/components';

import { radioArrows } from './radio-arrows';

/** The activities of "What you’re into": a level for each, or a card to choose (L2-306). */
@Component({
  selector: 'og-activities',
  imports: [Icon],
  templateUrl: './activities.html',
  styleUrl: './activities.scss',
})
export class Activities {
  readonly view = input.required<Personalisation>();
  readonly leveled = output<{ activity: Activity; level: Level }>();
  readonly toggled = output<Activity>();
  protected readonly hints = ACTIVITY_HINTS;
  protected readonly arrows = radioArrows;
  protected readonly levels: { id: Level; label: string }[] = [
    { id: 'love', label: 'Love' },
    { id: 'like', label: 'Like' },
    { id: 'never', label: 'Never' },
  ];

  protected levelOf(activity: Activity): Level {
    return this.view().level[activity] ?? 'neutral';
  }
}
