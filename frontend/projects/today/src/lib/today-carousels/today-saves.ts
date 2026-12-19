import { inject, Injectable, signal } from '@angular/core';
import { HouseholdRecordsClient } from '@oggio/api';
import type { EventSaver } from '@oggio/components';

/** The poster hearts on Today save as Save event does (L2-137 criterion 6, L2-244 criterion 11). */
@Injectable()
export class TodaySaves implements EventSaver {
  private readonly records = inject(HouseholdRecordsClient);
  /** Set when a save fails, so the page can say so once. */
  readonly failed = signal(0);

  async save(eventId: string) {
    try {
      await this.records.record({ listingId: eventId });
      return true;
    } catch {
      this.failed.update((count) => count + 1);
      return false;
    }
  }
}
