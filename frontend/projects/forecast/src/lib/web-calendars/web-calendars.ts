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
import {
  Button,
  FormField as Field,
  InlineMessage,
  Link,
  Select,
  type Choice,
} from '@oggio/components';
import { FAMILY } from '@oggio/api';
import { areas } from './areas';
import { CalendarClient, type Progress, type PublicCollection } from './calendar-client';
import { openFiles } from './import-client';
import { domains } from './public-feeds';
import { libraries, type CalendarKey } from './published-calendar';

// Set only for the static build that includes an operator-generated city file.
declare const OGGIO_TORONTO: boolean;
declare const OGGIO_LIBRARIES: boolean;

@Component({
  imports: [Button, Field, FormField, InlineMessage, Link, Select],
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
  private readonly app = !!inject(FAMILY, { optional: true });
  private readonly hasLibraries =
    this.app || (typeof OGGIO_LIBRARIES !== 'undefined' && OGGIO_LIBRARIES);
  protected readonly cityAvailable = this.bundled || this.app;
  protected readonly libraries = libraries;
  private readonly choice = signal({ area: '', domain: this.cityAvailable ? 'city' : 'music' });
  protected readonly areaChoices: Choice[] = areas.map(({ name }) => ({
    value: name,
    label: name,
  }));
  protected readonly fields = form(this.choice);
  protected readonly area = computed(() => areas.find((area) => area.name === this.choice().area));
  protected readonly branches = computed(() =>
    this.hasLibraries ? (this.area()?.libraries ?? []) : [],
  );
  protected readonly domainChoices = computed((): Choice[] => {
    const toronto = this.area()?.extra === 'toronto';
    return [
      ...(this.cityAvailable && toronto
        ? [{ value: 'city', label: 'Toronto recreation and library' }]
        : []),
      { value: 'all', label: this.cityAvailable ? 'All calendars' : 'All categories' },
      ...this.branches().map((key) => ({ value: key, label: libraries[key].provider })),
      ...(toronto
        ? domains.map((domain) => ({
            value: domain,
            label: this.cityAvailable ? 'Togather · ' + domain + ' and Artsdata' : domain,
          }))
        : []),
    ];
  });
  private readonly localFiles = computed<CalendarKey[]>(() => {
    const keys: CalendarKey[] = [...this.branches()];
    if (this.cityAvailable && this.area()?.extra === 'toronto') keys.unshift('city');
    return keys;
  });
  protected readonly selectedFile = computed(() =>
    this.localFiles().find((k) => k === this.choice().domain),
  );
  protected readonly localCredits = computed(() =>
    new Intl.ListFormat('en-CA').format(
      this.localFiles().map((key) =>
        key === 'city' ? 'Toronto recreation and library' : libraries[key].provider,
      ),
    ),
  );
  protected readonly combined = computed(
    () => this.choice().domain === 'all' && !!this.localFiles().length,
  );

  protected resetCalendar(area: string) {
    const toronto = areas.find((entry) => entry.name === area)?.extra === 'toronto';
    this.fields.domain().value.set(toronto ? (this.cityAvailable ? 'city' : 'music') : 'all');
    this.failed.set(false);
  }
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
      const file = this.selectedFile();
      const result = file
        ? await this.client.publishedFile(file, this.days(), this.controller.signal, this.bundled)
        : await this.client.load(
            area,
            domain === 'city' ? 'music' : domain,
            this.days(),
            this.currentTime(),
            this.controller.signal,
            (value) => this.progress.set(value),
            this.combined() ? { bundled: this.bundled, keys: this.localFiles() } : undefined,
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
