import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, output, signal } from '@angular/core';
import {
  eventTime,
  HouseholdRecordsClient,
  OutingsClient,
  SharingClient,
  type Pick,
} from '@oggio/api';
import { Alert, Button, Icon, NotInterestedButton, PickCard, ShareLink } from '@oggio/components';
import { REASONS } from '../reasons';

export interface PickNotice {
  tone: 'danger' | 'success' | 'warning' | 'info';
  text: string;
  undo?: () => void;
}

interface Clash {
  title: string;
  start: string;
  end: string;
}

@Component({
  selector: 'og-today-pick',
  imports: [Alert, Button, Icon, NotInterestedButton, PickCard, ShareLink],
  templateUrl: './today-pick.html',
  styleUrl: './today-pick.scss',
})
export class TodayPick {
  readonly pick = input.required<Pick>();
  readonly canRephrase = input(false);
  readonly notice = output<PickNotice | undefined>();
  private readonly outings = inject(OutingsClient);
  private readonly records = inject(HouseholdRecordsClient);
  private readonly sharing = inject(SharingClient);
  /** L2-285: where Share goes, once the server says sharing is on. */
  protected readonly share = computed(() => this.sharing.address('event', this.pick().id));
  protected readonly saveState = signal<'idle' | 'pending' | 'saved' | 'failed'>('idle');
  protected readonly saveLabel = computed(
    () =>
      ({ idle: 'Save event', pending: 'Saving…', saved: 'Event saved', failed: 'Retry save' })[
        this.saveState()
      ],
  );
  private readonly reasons = inject(REASONS);
  protected readonly reworded = signal<string | undefined>(undefined);
  protected readonly rephrasing = signal(false);
  protected readonly planId = linkedSignal(() => this.pick().todayPlanId ?? null);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly clash = signal<Clash | undefined>(undefined);
  protected readonly label = computed(() => {
    if (this.busy()) return this.planId() ? 'Removing…' : 'Adding…';
    if (this.error()) return 'Try again';
    if (this.clash()) return 'Clashes with your plans';
    return this.planId() ? 'In today’s plans' : 'Add to today’s plans';
  });

  constructor() {
    void this.sharing.check();
  }

  protected async saveEvent() {
    const listingId = this.pick().id;
    if (!listingId || this.saveState() === 'pending' || this.saveState() === 'saved') return;
    this.saveState.set('pending');
    try {
      await this.records.record({ listingId });
      this.saveState.set('saved');
    } catch {
      this.saveState.set('failed');
    }
  }

  protected async toggle() {
    const { id: eventId, title } = this.pick();
    if (!eventId || this.busy() || this.clash()) return;
    const id = this.planId();
    this.busy.set(true);
    this.error.set('');
    this.notice.emit(undefined);
    try {
      if (id) {
        await this.outings.removeTodayPlan(id);
        this.planId.set(null);
        this.notice.emit({
          tone: 'info',
          text: 'Removed from today’s plans.',
          undo: () => this.toggle(),
        });
      } else {
        const saved = await this.outings.addTodayPlan(eventId);
        this.planId.set(saved.id);
        this.notice.emit({
          tone: 'success',
          text: 'Added “' + title + '” to today’s plans.',
          undo: () => this.toggle(),
        });
      }
    } catch (error) {
      const response = error instanceof HttpErrorResponse ? error : null;
      const clash: Clash | undefined =
        response?.status === 409 ? response.error?.clashesWith : undefined;
      if (clash) {
        // A weekly plan answers with the time of day alone.
        const time = (value: string) =>
          eventTime(value.includes('T') ? value : '2026-01-01T' + value);
        const start = time(clash.start);
        this.clash.set({ title: clash.title, start, end: time(clash.end) });
        this.notice.emit({
          tone: 'warning',
          text: 'That clashes with ' + clash.title + ' at ' + start + '.',
        });
        return;
      }
      const message =
        response?.status === 410 || (!id && response?.status === 404)
          ? 'That one has started. Try another.'
          : id
            ? 'Couldn’t remove it from today’s plans. Please try again.'
            : 'Couldn’t add it to today’s plans. Please try again.';
      this.error.set(message);
      this.notice.emit({ tone: 'danger', text: message });
    } finally {
      this.busy.set(false);
    }
  }

  protected async rephrase() {
    if (this.rephrasing()) return;
    this.rephrasing.set(true);
    this.notice.emit(undefined);
    const item = this.pick();
    const reason = await this.reasons.explain(item).catch(() => item.reason);
    this.reworded.set(reason !== item.reason ? reason : undefined);
    if (!this.reworded())
      this.notice.emit({ tone: 'warning', text: 'Local wording is unavailable.' });
    this.rephrasing.set(false);
  }
}
