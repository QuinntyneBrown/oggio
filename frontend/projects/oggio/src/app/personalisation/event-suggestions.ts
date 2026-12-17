import { Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { ACCOUNTS, FAMILY, PersonalisationClient } from '@oggio/api';
import {
  Button,
  Destination,
  Icon,
  NotInterestedButton,
  PageHeading,
  Skeleton,
} from '@oggio/components';

@Component({
  imports: [Button, Destination, Icon, NotInterestedButton, PageHeading, Skeleton],
  selector: 'og-event-suggestions',
  styleUrl: './event-suggestions.scss',
  templateUrl: './event-suggestions.html',
})
export class EventSuggestions {
  private readonly params = toSignal(inject(ActivatedRoute).paramMap, { requireSync: true });
  private readonly account = inject(ACCOUNTS).account;
  private readonly family = inject(FAMILY).state;
  private readonly api = inject(PersonalisationClient);
  protected readonly key = computed(() => {
    if (!this.account() || this.family()?.next !== null) return undefined;
    return /(?:^|-)([\da-f]{16})$/i.exec(this.params().get('slug') ?? '')?.[1];
  });
  protected readonly data = this.api.event(this.key);
  protected readonly restoring = signal(false);
  protected readonly failed = signal(false);

  protected async bringBack(id: string) {
    this.restoring.set(true);
    this.failed.set(false);
    try {
      await this.api.bringBack(id);
    } catch {
      this.failed.set(true);
    } finally {
      this.restoring.set(false);
    }
  }
}
