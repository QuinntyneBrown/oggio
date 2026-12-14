import {
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { form, FormField } from '@angular/forms/signals';
import { Button, InlineMessage } from '@oggio/components';
import { FAMILY } from '@oggio/api';
import { areas } from './areas';
import { CalendarClient, type Progress, type PublicCollection } from './calendar-client';
import { openFiles } from './import-client';
import { domains } from './public-feeds';

// Set only for the static build that includes an operator-generated city file.
declare const OGGIO_TORONTO: boolean;

@Component({
  imports: [Button, FormField, InlineMessage],
  selector: 'og-web-calendars',
  styleUrl: './web-calendars.scss',
  templateUrl: './web-calendars.html',
})
export class WebCalendars {
  readonly visible = input.required<boolean>();
  readonly dismissible = input(true);
  readonly homeZone = input.required<string>();
  readonly days = input.required<7 | 30>();
  readonly currentTime = input.required<number>();
  readonly opened = output<PublicCollection>();
  readonly dismissed = output<void>();
  private readonly client = new CalendarClient();
  private controller?: AbortController;
  private readonly bundled = typeof OGGIO_TORONTO !== 'undefined' && OGGIO_TORONTO;
  protected readonly cityAvailable = this.bundled || !!inject(FAMILY, { optional: true });
  private readonly choice = signal({ area: '', domain: this.cityAvailable ? 'city' : 'music' });
  protected readonly areas = areas;
  protected readonly domains = domains;
  protected readonly fields = form(this.choice);
  protected readonly area = computed(() => areas.find((area) => area.name === this.choice().area));
  protected readonly cityOnly = computed(
    () => this.cityAvailable && this.area()?.extra === 'toronto' && this.choice().domain === 'city',
  );
  protected readonly sites = computed(() => {
    const names = ['Artsdata'];
    const area = this.area();
    switch (area?.extra) {
      case 'ottawa':
        names.push('613cal', 'OttRec');
        break;
      case 'toronto':
        names.push('Togather');
        break;
      case 'quebec':
        names.push('Données Québec');
        break;
      case 'edmonton':
      case 'calgary':
        names.push('the City of ' + area.name);
    }
    return new Intl.ListFormat('en-CA').format(names);
  });
  protected readonly busy = signal(false);
  protected readonly broad = computed(
    () => this.area()?.extra === 'toronto' && this.choice().domain === 'all',
  );
  protected readonly progress = signal<Progress | undefined>(undefined);
  protected readonly invalidFile = signal(false);
  protected readonly fileZone = computed(() => this.area()?.zone ?? this.homeZone());
  protected readonly failed = signal(false);

  constructor() {
    effect(() => {
      if (!this.visible()) {
        this.controller?.abort();
        this.progress.set(undefined);
        this.invalidFile.set(false);
        this.failed.set(false);
      }
    });
    inject(DestroyRef).onDestroy(() => this.controller?.abort());
  }

  protected cancel() {
    this.controller?.abort();
    if (this.dismissible()) this.dismissed.emit();
  }

  protected finish() {
    const progress = this.progress();
    if (!progress) return;
    this.controller?.abort();
    this.opened.emit(progress.result);
  }

  protected async import(input: HTMLInputElement) {
    const files = Array.from(input.files ?? []);
    input.value = '';
    if (!files.length || this.busy()) return;
    this.busy.set(true);
    this.failed.set(false);
    this.invalidFile.set(false);
    this.controller = new AbortController();
    try {
      const result = await openFiles(
        {
          files,
          zone: this.fileZone(),
          days: this.days(),
          now: this.currentTime(),
        },
        this.controller.signal,
      );
      if (this.controller.signal.aborted) return;
      if (!result.events.length) this.invalidFile.set(true);
      else this.opened.emit(result);
    } catch {
      if (!this.controller.signal.aborted) this.invalidFile.set(true);
    } finally {
      this.busy.set(false);
    }
  }

  protected async open() {
    this.invalidFile.set(false);
    if (this.busy() || !this.area()) return;
    this.busy.set(true);
    this.progress.set(undefined);
    this.failed.set(false);
    this.controller = new AbortController();
    const { area, domain } = this.choice();
    try {
      const result = this.cityOnly()
        ? await this.client.cityFile(this.days(), this.controller.signal, this.bundled)
        : await this.client.load(
            area,
            domain === 'city' ? 'music' : domain,
            this.days(),
            this.currentTime(),
            this.controller.signal,
            (value) => this.progress.set(value),
            this.broad() && this.cityAvailable ? (this.bundled ? 'bundled' : 'shared') : undefined,
          );
      if (!this.controller.signal.aborted) this.opened.emit(result);
    } catch {
      if (!this.controller.signal.aborted) this.failed.set(true);
    } finally {
      this.busy.set(false);
      this.progress.set(undefined);
    }
  }
}
