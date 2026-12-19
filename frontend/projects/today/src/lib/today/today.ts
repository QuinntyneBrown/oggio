import { Component, computed, effect, inject, signal } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { from } from 'rxjs';
import { FAMILY, Notices, OutingsClient } from '@oggio/api';
import {
  Destination,
  FilmCredits,
  FilmSummary,
  Icon,
  PageHeading,
  Button,
  Toast,
  EmptyState,
  NextCard,
  NotInterestedButton,
  ListingSource,
  licenceSources,
} from '@oggio/components';
import { TodayCarousels } from '../today-carousels/today-carousels';
import { TodayEat } from '../today-eat/today-eat';
import { TodayStatus } from '../today-status/today-status';
import { TodayPick, type PickNotice } from '../today-pick/today-pick';
import { REASONS } from '../reasons';

@Component({
  selector: 'og-today',
  imports: [
    NgTemplateOutlet,
    Destination,
    FilmCredits,
    FilmSummary,
    Icon,
    PageHeading,
    Button,
    Toast,
    EmptyState,
    NextCard,
    NotInterestedButton,
    TodayCarousels,
    TodayEat,
    TodayStatus,
    TodayPick,
    ListingSource,
  ],
  styleUrl: './today.scss',
  templateUrl: './today.html',
})
export class Today {
  private readonly outings = inject(OutingsClient);
  protected readonly schedule = this.outings.today();
  protected readonly day = this.schedule.resource;
  protected readonly licences = computed(() =>
    this.day.hasValue() ? licenceSources(this.day.value().picks) : [],
  );
  private readonly preview = this.outings.forecast(() =>
    this.day.hasValue() && !this.day.value().picks.length && !this.day.value().films?.length
      ? 7
      : undefined,
  ).resource;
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
    const why = this.day.value().personalisationFilteredDay
      ? ' Your personalisation leaves them all out.'
      : this.day.value().plansFilledDay
        ? ' Your plans for today leave no room for more.'
        : checkedCount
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
  /** L2-236 criterion 3: who the picks are for and how far they reach. */
  protected readonly pickedFor = computed(() => {
    const state = this.household();
    if (!state || !this.day.hasValue()) return '';
    const value = (key: string) => this.answer(key) ?? '';
    const home = value('home');
    const names = [value('name')];
    // Older households have no answer for who is at home: name everyone they gave.
    if (!home || /partner|family/i.test(home)) names.push(value('partner-name'));
    if (!home || /kids|family/i.test(home))
      for (let i = 1; value('child' + i + '-name'); i++) names.push(value('child' + i + '-name'));
    const who = names.filter(Boolean);
    const limit = this.day.value().travelLimit ?? state.travelLimit ?? value('travel');
    const cars = value('cars');
    const travel =
      cars === 'None' ? 'on foot' : cars === 'One' ? 'one car' : cars ? 'two or more cars' : '';
    const reach = limit
      ? 'Within ' + limit + ' min' + (state.placeName ? ' of ' + state.placeName : '')
      : '';
    return [
      who.length
        ? 'Picked for ' + new Intl.ListFormat('en-CA').format(who)
        : 'Picked for your household',
      reach,
      travel,
    ]
      .filter(Boolean)
      .join(' · ');
  });
  protected readonly personalised = computed(
    () => this.day.hasValue() && !!this.day.value().personalisationFilteredDay,
  );
  private answer(key: string, index = 0) {
    return this.household()?.steps.find((step) => step.key === key)?.values?.[index];
  }
  private readonly reasons = inject(REASONS);
  protected readonly canRephrase = toSignal(from(this.reasons.available()), {
    initialValue: false,
  });
  protected readonly message = signal(inject(Notices).take());
  protected readonly notifications = signal<PickNotice[]>([]);

  constructor() {
    effect(() => this.outings.todayDate.set(this.date()));
  }

  protected announce(notice?: PickNotice) {
    this.message.set(undefined);
    this.notifications.set(notice ? [notice] : []);
  }
}
