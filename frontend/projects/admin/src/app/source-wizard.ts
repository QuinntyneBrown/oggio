import {
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { Button, PageHeading } from '@oggio/components';
import { AdminApi } from './admin-api';
import { JobsApi, type Mapping, type Revision, type Preview } from './jobs-api';
import { availability, suggest, type Suggestion } from './calendar-ai';

@Component({
  selector: 'og-source-wizard',
  imports: [Button, PageHeading, RouterLink],
  templateUrl: './source-wizard.html',
  styleUrl: './jobs.scss',
})
export class SourceWizard {
  private readonly api = inject(JobsApi);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  private readonly title = viewChild.required<ElementRef>('heading');
  readonly owner = inject(AdminApi).session()?.me?.role === 'Owner';
  readonly steps = ['Calendar address', 'Preview events', 'Review mappings', 'Approve'];
  readonly step = signal(0);
  readonly mapping = signal<Mapping>({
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
  readonly fields = [
    ['name', 'Source name'],
    ['region', 'Region'],
    ['zone', 'Time zone'],
    ['venue', 'Publisher venue'],
    ['latitude', 'Latitude'],
    ['longitude', 'Longitude'],
    ['credit', 'Attribution'],
    ['terms', 'Terms URL'],
    ['usage', 'Intended usage'],
  ] as const;
  readonly revision = signal<Revision | undefined>(undefined);
  readonly versions = signal<Revision[]>([]);
  readonly preview = signal<Preview | null>(null);
  readonly permission = signal(false);
  readonly blockers = computed(() => {
    const m = this.mapping();
    const missing = this.fields
      .filter(
        ([k]) => !['venue', 'latitude', 'longitude'].includes(k) && !String(m[k] ?? '').trim(),
      )
      .map(([, label]) => label);
    if (m.terms && !m.terms.startsWith('https://')) missing.push('Terms URL');
    return missing.join(', ');
  });
  readonly busy = signal(false);
  readonly issue = signal('');
  readonly duplicate = signal('');
  readonly message = signal('');
  readonly provider = signal('Gemini Nano');
  readonly available = signal('');
  readonly file = signal<File | undefined>(undefined);
  readonly consent = signal(false);
  readonly progress = signal('');
  readonly working = signal(false);
  readonly proposal = signal<Suggestion | null>(null);
  private active?: AbortController;
  private generation = 0;
  constructor() {
    this.destroy.onDestroy(() => this.cancelAI());
    const id = inject(ActivatedRoute).snapshot.paramMap.get('id');
    if (this.owner && id) {
      this.busy.set(true);
      void this.api
        .revisions(id)
        .then((list) => {
          if (!list.length) throw Error();
          this.versions.set(list);
          this.mapping.set(list[0].mapping);
          this.revision.set(list[0]);
        })
        .catch(() => this.issue.set('Could not open this calendar.'))
        .finally(() => this.busy.set(false));
    }
  }
  edit(key: keyof Mapping, value: string) {
    this.cancelAI();
    this.generation++;
    this.permission.set(false);
    this.issue.set('');
    this.message.set('');
    this.duplicate.set('');
    if (['url', 'venue', 'latitude', 'longitude', 'format', 'zone', 'region'].includes(key))
      this.preview.set(null);
    this.mapping.update((m) => ({
      ...m,
      [key]:
        key === 'latitude' || key === 'longitude' ? (value.trim() ? Number(value) : null) : value,
    }));
  }
  go(n: number) {
    this.cancelAI();
    this.generation++;
    this.step.set(n);
    this.permission.set(false);
    this.title().nativeElement.focus();
    if (n === 2) void this.check();
  }
  private error(e: unknown) {
    const detail = e instanceof HttpErrorResponse ? e.error : null;
    this.duplicate.set(detail?.duplicate ?? '');
    this.issue.set(
      detail?.duplicate
        ? 'This calendar already exists.'
        : e instanceof HttpErrorResponse && e.status === 409
          ? 'This calendar changed. Reopen it to see the latest revision.'
          : (detail?.detail ??
            'Could not complete this request. Check your connection and try again.'),
    );
  }
  async read() {
    if (this.busy()) return;
    this.cancelAI();
    this.busy.set(true);
    this.issue.set('');
    this.duplicate.set('');
    const generation = ++this.generation;
    try {
      const p = await this.api.preview(this.mapping(), this.revision());
      if (generation !== this.generation) return;
      this.preview.set(p);
      if (p.format && this.step() === 0) {
        this.mapping.update((m) => ({ ...m, format: p.format }));
      }
    } catch (e) {
      if (generation === this.generation) this.error(e);
    } finally {
      this.busy.set(false);
    }
  }
  async save(action: string, run = false) {
    if (this.busy()) return;
    this.cancelAI();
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
        'Saved revision ' +
          r.version +
          ' · ' +
          (r.enabled ? 'Enabled' : r.approved ? 'Paused' : 'Awaiting approval'),
      );
      if (run) {
        const result = await this.api.start(crypto.randomUUID(), [r.id]);
        await this.router.navigate(['/jobs/runs', result.id], {
          queryParams: result.existing ? { existing: 1 } : {},
        });
      } else if (action === 'approve') await this.router.navigate(['/jobs/sources', r.id]);
    } catch (e) {
      this.error(e);
    } finally {
      this.busy.set(false);
    }
  }
  local(iso: string) {
    try {
      return new Date(iso).toLocaleString('en-CA', {
        timeZone: this.mapping().zone,
        dateStyle: 'medium',
        timeStyle: 'short',
      });
    } catch {
      return iso;
    }
  }
  async check() {
    const provider = this.provider();
    this.available.set('Checking…');
    const state = await availability(provider).catch(() => 'unavailable');
    if (this.provider() === provider) this.available.set(state);
  }
  cancelAI() {
    this.active?.abort();
    this.active = undefined;
    this.working.set(false);
    this.proposal.set(null);
    this.progress.set('');
  }
  async ask() {
    const p = this.preview();
    if (!p || !this.consent() || this.working()) return;
    this.cancelAI();
    const controller = (this.active = new AbortController());
    this.working.set(true);
    this.progress.set('Preparing local model…');
    try {
      const result = await suggest(p, this.provider(), this.file(), controller.signal, (text) => {
        if (!controller.signal.aborted) this.progress.set(text);
      });
      if (controller.signal.aborted) return;
      this.proposal.set(result);
      this.progress.set('Review this suggestion before applying it.');
    } catch {
      if (!controller.signal.aborted)
        this.progress.set('No valid suggestion. Retry or continue with the manual mapping.');
    } finally {
      if (this.active === controller) this.working.set(false);
    }
  }
  accept() {
    const result = this.proposal(),
      p = this.preview();
    if (!result || !p) return;
    if (result.format !== this.mapping().format) this.edit('format', result.format);
    const venue = p.venues[result.venueIndex];
    if (result.zone !== 'unknown' && result.zone !== this.mapping().zone)
      this.edit('zone', result.zone);
    if (venue && venue !== this.mapping().venue) this.edit('venue', venue);
    this.cancelAI();
  }
}
