import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { afterNextRender, Component, computed, inject, Injector, signal } from '@angular/core';
import {
  ACTIVITY_HINTS,
  travelStep,
  PersonalisationClient,
  type Activity,
  type Level,
  type Personalisation,
  type PersonalisationChoices,
  type TimeOfDay,
} from '@oggio/api';
import { Button, Destination, Dialog, Icon, PageHeading, Skeleton } from '@oggio/components';

import { Preview } from './preview';

type Status = 'idle' | 'saving' | 'saved' | 'failed';

/** What a household asks Oggio to suggest (L2-305 to L2-316). Changes save as they are made. */
@Component({
  selector: 'og-personalisation',
  host: { class: 'og-ui' },
  imports: [Button, Destination, Dialog, Icon, PageHeading, Preview, Skeleton],
  templateUrl: './personalisation.html',
  styleUrl: './personalisation.scss',
})
export class PersonalisationPage {
  private readonly api = inject(PersonalisationClient);
  private readonly injector = inject(Injector);
  protected readonly view = signal<Personalisation | undefined>(undefined);
  protected readonly loadFailed = signal(false);
  protected readonly status = signal<Status>('idle');
  protected readonly confirmReset = signal(false);
  protected readonly resetting = signal(false);
  protected readonly announcement = signal('');
  protected readonly hints = ACTIVITY_HINTS;
  protected readonly levels: { id: Level; label: string }[] = [
    { id: 'love', label: 'Love' },
    { id: 'like', label: 'Like' },
    { id: 'never', label: 'Never' },
  ];
  protected readonly modes = [
    {
      id: 'mix',
      label: 'A mix, led by what you love',
      note: 'Loves come first, the rest fills in. Never means never.',
    },
    {
      id: 'only',
      label: 'Only the activities I choose',
      note: 'Pick films, and all you’ll see is films.',
    },
  ] as const;
  private readonly tiers = [
    { value: 0, label: 'Free only' },
    { value: 5, label: 'Up to $5' },
    { value: 10, label: 'Up to $10' },
    { value: 20, label: 'Up to $20' },
    { value: null, label: 'Any' },
  ];
  protected readonly prices = computed(() => {
    const price = this.view()?.priceMax;
    if (price == null || this.tiers.some((tier) => tier.value === price)) return this.tiers;
    return [...this.tiers, { value: price, label: 'Up to $' + price }].sort(
      (a, b) => (a.value ?? Infinity) - (b.value ?? Infinity),
    );
  });
  protected readonly times: TimeOfDay[] = ['morning', 'afternoon', 'evening'];
  protected readonly settings = [
    { value: 'any', label: 'Either' },
    { value: 'indoor', label: 'Indoors' },
    { value: 'outdoor', label: 'Outdoors' },
  ] as const;
  protected readonly discoveries = [
    { id: 'familiar', label: 'Stick to favourites', note: 'Mostly what you love' },
    { id: 'balanced', label: 'Balanced', note: 'Favourites, plus a few others' },
    { id: 'adventurous', label: 'Surprise us', note: 'More things you haven’t tried' },
  ] as const;
  protected readonly nothingHidden = computed(() => {
    const v = this.view();
    return !!v && v.hidden.length === 0 && v.mutedOrganisers.length === 0;
  });
  private pending?: PersonalisationChoices;
  private saving = false;

  constructor() {
    this.api.updates.pipe(takeUntilDestroyed()).subscribe((saved) => {
      if (!this.saving) this.view.set(saved);
    });
    this.load();
  }

  protected load() {
    this.loadFailed.set(false);
    const revision = this.api.revision();
    this.api.read().then(
      (view) => {
        if (revision === this.api.revision()) this.view.set(view);
      },
      () => {
        if (revision === this.api.revision()) this.loadFailed.set(true);
      },
    );
  }

  protected levelOf(activity: Activity): Level {
    return this.view()?.level[activity] ?? 'neutral';
  }

  protected setLevel(activity: Activity, level: Level) {
    const current = this.levelOf(activity);
    const next = current === level ? 'neutral' : level;
    this.change((v) => ({ level: { ...v.level, [activity]: next } }));
  }

  protected toggleOnly(activity: Activity) {
    this.change((v) => ({
      only: v.only.includes(activity)
        ? v.only.filter((a) => a !== activity)
        : [...v.only, activity],
    }));
  }

  protected toggleTime(time: TimeOfDay) {
    this.change((v) => ({
      timesOfDay: v.timesOfDay.includes(time)
        ? v.timesOfDay.filter((t) => t !== time)
        : this.times.filter((t) => t === time || v.timesOfDay.includes(t)),
    }));
  }

  protected setTravel(event: Event) {
    const minutes = Number((event.target as HTMLInputElement).value);
    this.change((v) => ({ travel: travelStep(v.travel, minutes) }));
  }

  protected unmute(organiser: string) {
    this.change((v) => ({ mutedOrganisers: v.mutedOrganisers.filter((o) => o !== organiser) }));
  }

  /** Arrow keys move through a radio group of buttons, as native radios do (L2-316). */
  protected arrows(event: KeyboardEvent) {
    const keys = ['ArrowRight', 'ArrowDown', 'ArrowLeft', 'ArrowUp'];
    if (!keys.includes(event.key)) return;
    const group = (event.currentTarget as HTMLElement).querySelectorAll<HTMLElement>(
      '[role="radio"]',
    );
    const items = [...group];
    const at = items.indexOf(document.activeElement as HTMLElement);
    if (at < 0) return;
    event.preventDefault();
    const step = keys.indexOf(event.key) < 2 ? 1 : -1;
    const next = items[(at + step + items.length) % items.length];
    next.focus();
    next.click();
  }

  protected change(patch: (v: Personalisation) => Partial<PersonalisationChoices>) {
    const v = this.view();
    if (!v) return;
    const next = { ...v, ...patch(v) };
    this.view.set(next);
    this.pending = this.choices(next);
    void this.flush();
  }

  protected retry() {
    const v = this.view();
    if (!v) return;
    this.pending = this.choices(v);
    void this.flush();
  }

  private choices(v: Personalisation): PersonalisationChoices {
    const { mode, level, only, priceMax, timesOfDay, setting, discovery, mutedOrganisers, travel } =
      v;
    return { mode, level, only, priceMax, timesOfDay, setting, discovery, mutedOrganisers, travel };
  }

  /** One save at a time. The latest choices win. */
  private async flush() {
    if (this.saving) return;
    this.saving = true;
    this.status.set('saving');
    try {
      while (this.pending) {
        const sending = this.pending;
        this.pending = undefined;
        const saved = await this.api.save(sending);
        // Keep what was chosen while this save was on its way.
        if (!this.pending) this.view.set(saved);
      }
      this.status.set('saved');
      this.announcement.set('Saved');
    } catch {
      this.status.set('failed');
      this.announcement.set('Couldn’t save. Try again.');
    } finally {
      this.saving = false;
    }
  }

  protected async bringBack(id: string, index: number) {
    const v = await this.api.bringBack(id).catch(() => undefined);
    if (!v) {
      this.announcement.set('Couldn’t bring it back. Try again.');
      return;
    }
    this.view.set(v);
    this.announcement.set('Brought back');
    // L2-313: focus the next row once the list has redrawn, or the heading when none is left.
    afterNextRender(
      () => {
        const rows = document.querySelectorAll<HTMLElement>('.hidden-list button');
        (
          rows[Math.min(index, rows.length - 1)] ?? document.getElementById('hidden-title')
        )?.focus();
      },
      { injector: this.injector },
    );
  }

  protected async startAgain() {
    this.resetting.set(true);
    try {
      this.view.set(await this.api.startAgain());
      this.confirmReset.set(false);
      this.announcement.set('Personalisation started again');
    } catch {
      this.announcement.set('Couldn’t start again. Try again.');
    } finally {
      this.resetting.set(false);
    }
  }

  protected date(at: string) {
    return new Intl.DateTimeFormat('en-CA', { day: 'numeric', month: 'short' }).format(
      Date.parse(at),
    );
  }

  protected capital(time: string) {
    return time[0].toUpperCase() + time.slice(1);
  }
}
