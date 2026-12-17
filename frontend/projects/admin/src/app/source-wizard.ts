import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  computed,
  ElementRef,
  inject,
  signal,
  viewChild,
  viewChildren,
} from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Button, Icon, Link, PageHeading, SkipLink } from '@oggio/components';
import { AdminApi } from './admin-api';
import { JobsApi, type Mapping, type Preview, type Revision } from './jobs-api';
import { SourceApproval } from './source-approval';
import { SourceAssist } from './source-assist';
import { kindOf } from './source-kinds';

interface Setting {
  key: keyof Mapping;
  label: string;
  how: string;
  optional?: boolean;
}
/** Changing one of these changes what a read finds, so the events are read again. */
const reading: (keyof Mapping)[] = ['url', 'venue', 'latitude', 'longitude', 'zone'];

/** Adds a source in four steps, or edits one, on a page of its own (L2-356). */
@Component({
  selector: 'og-source-wizard',
  imports: [Button, Icon, Link, PageHeading, RouterLink, SkipLink, SourceApproval, SourceAssist],
  templateUrl: './source-wizard.html',
  styleUrl: './source-wizard.scss',
})
export class SourceWizard {
  private readonly api = inject(JobsApi);
  private readonly router = inject(Router);
  private readonly marks = viewChildren<ElementRef<HTMLElement>>('mark');
  private readonly heading = viewChild<ElementRef<HTMLElement>>('heading');
  protected readonly owner = inject(AdminApi).session()?.me?.role === 'Owner';
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id');
  protected readonly steps = ['Source address', 'Preview events', 'Review settings', 'Approve'];
  protected readonly step = signal(this.id ? 2 : 0);
  protected readonly mapping = signal<Mapping>({
    url: '',
    name: '',
    zone: 'America/Toronto',
    format: 'ical',
    region: '',
    venue: '',
    latitude: null,
    longitude: null,
    credit: '',
    terms: '',
    usage: 'Hosted event listings',
  });
  protected readonly settings: Setting[] = [
    { key: 'format', label: 'Type of feed', how: 'Oggio works this out from the address.' },
    { key: 'zone', label: 'Time zone', how: 'Used for times the feed gives without a zone.' },
    { key: 'name', label: 'Source name', how: 'How the source is listed in Admin.' },
    { key: 'region', label: 'Region', how: 'The town or city that the events belong to.' },
    { key: 'credit', label: 'Credit', how: 'Named beside each event that families see.' },
    {
      key: 'terms',
      label: 'Terms page',
      how: 'Where the publisher says how listings may be used.',
    },
    { key: 'usage', label: 'Intended use', how: 'What the publisher’s permission covers.' },
    {
      key: 'venue',
      label: 'Venue',
      how: 'Only if the feed names a place without saying where it is. Copy the name exactly.',
      optional: true,
    },
  ];
  protected readonly places = [
    ['latitude', 'Latitude'],
    ['longitude', 'Longitude'],
  ] as const;
  protected readonly zones = [
    'America/Toronto',
    'America/Halifax',
    'America/Winnipeg',
    'America/Edmonton',
    'America/Vancouver',
    'America/St_Johns',
  ];
  protected readonly tones: Record<string, string> = {
    Found: 'good',
    Filled: 'good',
    Optional: 'quiet',
  };
  protected readonly actions: Record<string, string> = {
    draft: 'Saved as a draft',
    approve: 'Approved',
    pause: 'Paused',
    resume: 'Resumed',
    rollback: 'Restored',
  };
  protected readonly revision = signal<Revision | undefined>(undefined);
  protected readonly versions = signal<Revision[]>([]);
  protected readonly preview = signal<Preview | null>(null);
  /** The sample event that the results are for. */
  protected readonly tested = signal(0);
  protected readonly permission = signal(false);
  protected readonly busy = signal(false);
  protected readonly issue = signal('');
  protected readonly duplicate = signal('');
  protected readonly message = signal('');
  protected readonly missing = computed(() =>
    this.settings.filter((s) => this.state(s) === 'Needed'),
  );
  protected readonly title = computed(() => {
    const r = this.revision();
    return r ? `${r.approved ? 'Edit' : 'Review'} ${r.mapping.name || 'a draft'}` : 'Add a source';
  });
  protected readonly about = computed(() =>
    this.revision()
      ? 'Check the events and the settings, then approve.'
      : 'Owners only. Nothing is published until you approve it.',
  );
  protected readonly headings = computed(() => [
    'Where are the events?',
    'Do these look right?',
    'How should it be read?',
    `Approve ${this.mapping().name}?`,
  ]);
  protected readonly host = computed(() =>
    URL.canParse(this.mapping().url) ? new URL(this.mapping().url).host : '',
  );
  protected readonly hint = computed(() => {
    if (this.step() !== 2) return '';
    const n = this.missing().length;
    if (n) return n === 1 ? '1 setting needed' : `${n} settings needed`;
    return this.good() ? 'All settings filled' : 'Check again before approval';
  });
  /** Whether the events were read well with the settings as they stand. */
  private readonly good = computed(() => !!this.preview()?.accepted && !this.preview()?.blocker);
  private generation = 0;

  constructor() {
    if (!this.owner || !this.id) return;
    this.busy.set(true);
    void this.api
      .revisions(this.id)
      .then((list) => {
        if (!list.length) throw Error();
        this.versions.set(list);
        this.mapping.set(list[0].mapping);
        this.revision.set(list[0]);
      })
      .catch(() => this.issue.set('Couldn’t open this source.'))
      .finally(() => this.busy.set(false));
  }
  protected kind(format: string) {
    return kindOf(format);
  }
  protected can(step: number) {
    if (step === 1) return this.good();
    if (step === 2) return !!this.preview()?.format || !!this.revision() || step === this.step();
    return step === 0 || (this.good() && !this.missing().length);
  }
  protected state(s: Setting) {
    const value = String(this.mapping()[s.key] ?? '').trim();
    if (s.key === 'format') return this.preview()?.format ? 'Found' : 'Check';
    if (!value) return s.optional ? 'Optional' : 'Needed';
    if (s.key === 'terms' && !value.startsWith('https://')) return 'Needed';
    return s.key === 'zone' && this.preview()?.localTimes ? 'Check' : 'Filled';
  }
  /** What a setting gives for the event under test. */
  protected result(key: keyof Mapping) {
    const sample = this.preview()?.samples[this.tested()];
    if (!sample) return '';
    if (key === 'format') return `${this.preview()!.accepted} events`;
    if (key === 'zone') return this.local(sample.start);
    return key === 'venue' ? sample.venue : '';
  }
  protected change(key: keyof Mapping, value: string) {
    const place = key === 'latitude' || key === 'longitude';
    this.edit({ [key]: place ? (value.trim() ? Number(value) : null) : value });
  }
  protected edit(values: Partial<Mapping>) {
    this.generation++;
    this.permission.set(false);
    this.issue.set('');
    this.message.set('');
    this.duplicate.set('');
    if (reading.some((key) => key in values)) this.preview.set(null);
    this.mapping.update((m) => ({ ...m, ...values }));
  }
  protected go(step: number) {
    this.step.set(step);
    this.permission.set(false);
    this.issue.set('');
    this.message.set('');
    window.scrollTo(0, 0);
    this.heading()?.nativeElement.focus({ preventScroll: true });
    // The steps scroll sideways on a phone.
    this.marks()[step].nativeElement.scrollIntoView({ block: 'nearest', inline: 'center' });
  }
  private fail(e: unknown) {
    const detail = e instanceof HttpErrorResponse ? e.error : null;
    this.duplicate.set(detail?.duplicate ?? '');
    this.issue.set(
      detail?.duplicate
        ? 'Oggio already has this source.'
        : e instanceof HttpErrorResponse && e.status === 409
          ? 'Someone changed this source. Open it again to see the latest version.'
          : (detail?.detail ?? 'That didn’t work. Check your connection and try again.'),
    );
  }
  protected async read() {
    if (this.busy()) return;
    this.busy.set(true);
    this.issue.set('');
    this.message.set('');
    this.duplicate.set('');
    const generation = ++this.generation;
    try {
      const found = await this.api.preview(this.mapping(), this.revision());
      if (generation !== this.generation) return;
      const { format } = this.mapping();
      // The type that was found is the one to use. With events read, nothing else can be wrong.
      const settled = !!found.accepted && !!found.format && found.format !== format;
      this.preview.set(settled ? { ...found, blocker: null } : found);
      this.tested.set(0);
      if (found.format) this.mapping.update((m) => ({ ...m, format: found.format }));
    } catch (e) {
      if (generation === this.generation) this.fail(e);
    } finally {
      this.busy.set(false);
    }
  }
  protected async save(action: string, run = false) {
    if (this.busy()) return;
    this.busy.set(true);
    this.issue.set('');
    try {
      const r = await this.api.save(this.mapping(), action, this.revision(), this.permission());
      this.revision.set(r);
      this.versions.update((list) => [r, ...list]);
      this.mapping.set(r.mapping);
      this.permission.set(false);
      if (action === 'rollback') this.preview.set(null);
      this.message.set(
        action === 'rollback'
          ? 'Restored as a draft. Approve it to read it again.'
          : 'Saved as a draft. Oggio reads it once you approve it.',
      );
      if (run) {
        const result = await this.api.start(crypto.randomUUID(), [r.id]);
        await this.router.navigate(['/jobs/runs', result.id], {
          queryParams: result.existing ? { existing: 1 } : {},
        });
      } else if (action === 'approve') await this.router.navigate(['/jobs/sources', r.id]);
    } catch (e) {
      this.fail(e);
    } finally {
      this.busy.set(false);
    }
  }
  protected when(iso: string) {
    return new Date(iso).toLocaleString('en-CA', { dateStyle: 'medium', timeStyle: 'short' });
  }
  protected local(iso: string) {
    try {
      return new Date(iso).toLocaleString('en-CA', {
        timeZone: this.mapping().zone,
        month: 'short',
        day: 'numeric',
        hour: 'numeric',
        minute: '2-digit',
      });
    } catch {
      return iso;
    }
  }
}
