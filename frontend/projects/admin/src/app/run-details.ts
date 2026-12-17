import { Component, computed, input, model } from '@angular/core';
import type { Detail } from './jobs-api';

function size(bytes: number) {
  if (bytes < 1024) return bytes + ' B';
  return bytes < 1048576
    ? Math.round(bytes / 1024) + ' KB'
    : (bytes / 1048576).toLocaleString('en-CA', { maximumFractionDigits: 1 }) + ' MB';
}

/** When a run was asked for, started and ended, what ran it, and the numbers few need (L2-360). */
@Component({
  selector: 'og-run-details',
  template: `<header>
      <h2 id="run-details">Times and details</h2>
      <button type="button" class="text-action" (click)="utc.set(!utc())">
        {{ utc() ? 'Show local time' : 'Show UTC' }}
      </button>
    </header>
    <dl>
      @for (fact of facts(); track fact[0]) {
        <div>
          <dt>{{ fact[0] }}</dt>
          <dd>{{ fact[1] }}</dd>
        </div>
      }
    </dl>
    @if (rows().length) {
      <details>
        <summary>Every source’s numbers</summary>
        <div class="scroll" tabindex="0" role="group" aria-label="Every source’s numbers">
          <table>
            <thead>
              <tr>
                @for (head of heads; track head) {
                  <th scope="col">{{ head }}</th>
                }
              </tr>
            </thead>
            <tbody>
              @for (row of rows(); track row.id) {
                <tr>
                  <th scope="row">{{ row.name }}</th>
                  @for (cell of row.cells; track $index) {
                    <td>{{ cell ?? '—' }}</td>
                  }
                </tr>
              }
            </tbody>
          </table>
        </div>
      </details>
    }`,
  styleUrl: './run-details.scss',
})
export class RunDetails {
  readonly run = input.required<Detail>();
  readonly names = input.required<Map<string, string>>();
  readonly time = input.required<(value: unknown) => string>();
  readonly utc = model(false);

  protected readonly heads = [
    'Source',
    'Unchanged',
    'Left out',
    'Listed twice',
    'Requests',
    'Size',
    'Next due',
  ];
  protected readonly facts = computed(() => {
    const run = this.run();
    const live = ['Queued', 'Running'].includes(run.status);
    const when = (value: string | null, otherwise: string) =>
      value ? this.time()(value) : otherwise;
    return [
      ['Asked for', this.time()(run.queuedAt)],
      ['Started', when(run.startedAt, live ? 'Not yet' : 'Never')],
      ['Ended', when(run.endedAt, live ? 'Not yet' : '—')],
      ['Run', run.id],
      ['Version', run.version ?? '—'],
      ['Execution', run.execution ?? '—'],
      ...(run.platform ? [['Platform', run.platform]] : []),
      ...(run.uniqueChecked == null
        ? []
        : [['Different events checked', run.uniqueChecked.toLocaleString('en-CA')]]),
    ];
  });
  protected readonly rows = computed(() =>
    this.run().results.map((a) => ({
      id: a.source,
      name: this.names().get(a.source) ?? a['host'],
      cells: [
        a['unchanged'],
        a['rejected'],
        a['duplicates'],
        a['requests'],
        a['bytes'] == null ? null : size(Number(a['bytes'])),
        a['nextDue'] ? this.time()(a['nextDue']) : null,
      ],
    })),
  );
}
