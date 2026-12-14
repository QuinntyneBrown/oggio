import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { animationFrameScheduler, auditTime, from, fromEvent, map } from 'rxjs';
import { FAMILY, Notices, OutingsClient, type Pick } from '@oggio/api';
import {
  PageHeading,
  PickCard,
  PickSummary,
  Button,
  Icon,
  ComingUp,
  ContainerGridStack,
  Toast,
  EmptyState,
  NextCard,
  TopBar,
  type DayPreview,
} from '@oggio/components';
import { TodayStatus } from '../today-status/today-status';
import { REASONS } from '../reasons';
@Component({
  selector: 'og-today',
  imports: [
    PageHeading,
    PickCard,
    PickSummary,
    Button,
    Icon,
    ComingUp,
    ContainerGridStack,
    Toast,
    EmptyState,
    NextCard,
    TopBar,
    TodayStatus,
  ],
  styleUrl: './today.scss',
  templateUrl: './today.html',
})
export class Today {
  protected readonly day = inject(OutingsClient).today();
  private readonly desktop = window.matchMedia?.('(min-width: 48rem)');
  private readonly wide =
    this.desktop &&
    toSignal(
      // Transient breakpoint changes during layout must not clear and refetch the preview.
      fromEvent(this.desktop, 'change').pipe(
        auditTime(0, animationFrameScheduler),
        map(() => this.desktop.matches),
      ),
      { initialValue: this.desktop.matches },
    );
  private readonly preview = inject(OutingsClient).forecast(() => {
    if (!this.day.hasValue()) return undefined;
    const lead = this.day.value().picks[0];
    return !lead || (!lead.sample && this.wide?.()) ? 7 : undefined;
  });
  private readonly week = computed(() => {
    if (!this.preview.hasValue() || !this.day.hasValue()) return [];
    const week = this.preview.value();
    return Array.isArray(week) && week[0]?.date === this.day.value().date ? week : [];
  });
  protected readonly tomorrowPick = computed(() => {
    const week = this.week();
    if (!week.length) return undefined;
    // Advance the household's calendar date without applying the browser's time zone.
    const next = new Date(week[0].date);
    next.setUTCDate(next.getUTCDate() + 1);
    const tomorrow = next.toISOString().slice(0, 10);
    const pick = week.find((day) => day?.date === tomorrow)?.picks?.[0];
    return pick?.title && pick.reason ? pick : undefined;
  });
  protected readonly previewDays = computed<DayPreview[]>(() => {
    const upcoming = this.week().slice(1, 5);
    if (!upcoming.length) return [];
    const formatter = new Intl.DateTimeFormat('en-GB', {
      weekday: 'short',
      day: 'numeric',
      timeZone: 'UTC',
    });
    return upcoming.map((day) => ({
      isoDate: day.date,
      date: formatter.format(new Date(day.date)),
      pick: day.picks[0]?.title,
      confidence:
        day.confidence === 'Verified'
          ? 'verified'
          : day.confidence === 'Likely'
            ? 'likely'
            : day.confidence === 'Early look'
              ? 'early'
              : undefined,
    }));
  });
  private readonly household = inject(FAMILY).state;
  protected readonly name = computed(() => this.answer('name'));
  protected readonly summary = computed(() => {
    if (!this.day.hasValue()) return '';
    const { checkedCount, travelLimit, travelMode, planLabel } = this.day.value();
    // Legacy households can have a larger limit than the setup slider displays.
    const limit = travelLimit ?? this.answer('travel');
    const mode = travelMode ?? (this.answer('cars') === 'None' ? 'walk' : 'drive');
    const range = limit ? ` within a ${limit}-minute ${mode}` : ' nearby';
    const checked = `We checked ${checkedCount} ${checkedCount === 1 ? 'listing' : 'listings'}${range}.`;
    const children = this.household()
      ?.steps.filter((step) => /^child\d+-name$/.test(step.key))
      .flatMap((step) => step.values ?? []);
    const who = children?.length ? new Intl.ListFormat('en-CA').format(children) : 'your household';
    const why = checkedCount
      ? ` ${checkedCount === 1 ? 'It didn’t suit' : 'None suited'} ${who}${planLabel ? ' around ' + planLabel : ''}.`
      : '';
    return `${checked}${why} A slow day at home is a fine plan${this.name() ? ', ' + this.name() : ''}.`;
  });
  protected readonly date = computed(() => {
    // The API date is already local to the household. Never shift it into the browser's zone.
    const date = this.day.hasValue() ? this.day.value().date : undefined;
    const timeZone = date ? 'UTC' : this.answer('location', 2);
    return new Intl.DateTimeFormat('en-GB', {
      weekday: 'long',
      day: 'numeric',
      month: 'long',
      timeZone,
    }).format(date ? Date.parse(date) : Date.now());
  });
  private answer(key: string, index = 0) {
    return this.household()?.steps.find((step) => step.key === key)?.values?.[index];
  }
  private readonly reasons = inject(REASONS);
  protected readonly canRephrase = toSignal(from(this.reasons.available()), {
    initialValue: false,
  });
  protected readonly busy = signal(false);
  protected readonly reworded = signal<string | undefined>(undefined);
  protected readonly message = signal<'success' | 'info' | 'warning' | undefined>(
    inject(Notices).take(),
  );

  protected async rephrase(item: Pick) {
    if (this.busy()) return;
    this.busy.set(true);
    this.message.set(undefined);
    const reason = await this.reasons.explain(item).catch(() => item.reason);
    this.reworded.set(reason !== item.reason ? reason : undefined);
    if (!this.reworded()) this.message.set('warning');
    this.busy.set(false);
  }
}
