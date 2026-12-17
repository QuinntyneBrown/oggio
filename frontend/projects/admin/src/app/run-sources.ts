import { Component, computed, inject, input, output, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Alert, Button, Dialog } from '@oggio/components';
import { JobsApi, type Source } from './jobs-api';

/** Names what will be read before a run starts, then opens the new run. */
@Component({
  selector: 'og-run-sources',
  imports: [Alert, Button, Dialog],
  template: `<og-dialog [heading]="question()" [(open)]="open" [busy]="busy()">
    <p>
      {{ due() }} due now
      @if (pending().length - due(); as skips) {
        · {{ skips }} expected to be skipped
      }
    </p>
    <ul>
      @for (s of pending(); track s.id) {
        <li>
          <strong>{{ s.name }}</strong>
          <span
            >{{ s['skip'] ?? s.host }} {{ s['skip'] && s.nextDue ? time()(s.nextDue) : '' }}</span
          >
        </li>
      }
    </ul>
    @if (failed()) {
      <og-alert tone="danger"
        >Couldn’t start the run. Check your access and the sources, then try again.</og-alert
      >
    }
    <og-button actions variant="secondary" [disabled]="busy()" (activated)="open.set(false)"
      >Cancel</og-button
    >
    <og-button actions [loading]="busy()" (activated)="start()">Run now</og-button>
  </og-dialog>`,
  styles: `
    :host {
      display: contents;
    }
    ul {
      display: grid;
      gap: 0.5rem;
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li {
      display: grid;
      overflow-wrap: anywhere;
    }
    li span {
      color: var(--muted);
      font: var(--secondary);
    }
  `,
})
export class RunSources {
  private readonly api = inject(JobsApi);
  private readonly router = inject(Router);
  readonly sources = input.required<Source[]>();
  readonly time = input.required<(value: unknown) => string>();
  readonly started = output<void>();

  protected readonly open = signal(false);
  protected readonly busy = signal(false);
  protected readonly failed = signal(false);
  protected readonly pending = signal<Source[]>([]);
  protected readonly due = computed(() => this.pending().filter((s) => !s['skip']).length);
  protected readonly question = computed(() => {
    const all = this.pending();
    return `Run ${all.length === 1 ? all[0].name : `${all.length} sources`} now?`;
  });
  private request = '';
  private all = false;

  /** Asks about these sources, or about every one that runs when there are no IDs. */
  ask(ids: string[] | null) {
    const chosen = this.sources().filter((s) => (ids ? ids.includes(s.id) : s['enabled']));
    if (!chosen.length) return;
    this.all = !ids;
    this.request = crypto.randomUUID();
    this.failed.set(false);
    this.pending.set(chosen);
    this.open.set(true);
  }
  protected async start() {
    if (this.busy()) return;
    this.busy.set(true);
    this.failed.set(false);
    const ids = this.pending().map((s) => s.id);
    try {
      const run = await this.api.start(this.request, this.all ? null : ids, ids);
      this.open.set(false);
      this.started.emit();
      await this.router.navigate(['/jobs/runs', run.id], {
        queryParams: run.existing ? { existing: 1 } : {},
      });
    } catch {
      this.failed.set(true);
    } finally {
      this.busy.set(false);
    }
  }
}
