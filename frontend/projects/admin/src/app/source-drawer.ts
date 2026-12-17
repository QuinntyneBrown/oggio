import { Component, computed, effect, inject, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button, Dialog, Icon, Link, type IconName } from '@oggio/components';
import { JobsApi, type Attempt, type Source } from './jobs-api';
import { kindOf } from './source-kinds';
import {
  again,
  ago,
  changes,
  next,
  reasons,
  schedule,
  tones,
  type Timetable,
} from './source-words';

/** One source over the list: what is wrong, its facts, its last runs and what an owner can do (L2-355). */
@Component({
  selector: 'og-source-drawer',
  imports: [Button, Dialog, Icon, Link, RouterLink],
  templateUrl: './source-drawer.html',
  styleUrl: './source-drawer.scss',
})
export class SourceDrawer {
  private readonly api = inject(JobsApi);
  readonly open = input.required<boolean>();
  readonly source = input<Source>();
  /** Its reads, newest first. Null while they load. */
  readonly runs = input<Attempt[] | null>(null);
  readonly failing = input(false);
  readonly owner = input(false);
  readonly times = input.required<Timetable>();
  readonly time = input.required<(value: unknown) => string>();
  readonly closed = output<void>();
  readonly ran = output<void>();
  readonly every = output<void>();
  readonly reload = output<void>();
  readonly changed = output<void>();

  protected readonly busy = signal(false);
  protected readonly said = signal('');
  protected readonly problem = signal('');
  constructor() {
    // What was said belongs to the source it was said of.
    effect(() => {
      if (this.open()) return;
      this.said.set('');
      this.problem.set('');
    });
  }
  protected readonly tones = tones;
  protected readonly reasons = reasons;
  protected readonly again = again;
  protected readonly changes = changes;
  protected readonly marks: Record<string, [IconName, string]> = {
    Completed: ['check-circle', 'good'],
    Partial: ['alert-triangle', 'check'],
    Failed: ['alert-circle', 'bad'],
  };
  protected readonly failed = computed(() => this.source()?.status === 'Failed');
  protected readonly wrong = computed(
    () => !['Healthy', 'Paused'].includes(this.source()?.status ?? 'Healthy'),
  );
  protected readonly facts = computed(() => {
    const s = this.source()!;
    const length = s['seconds'] == null ? '' : ` · ${s['seconds']} s`;
    const last = s['lastAttempt'] ? this.ago(s['lastAttempt']) + length : 'Never';
    return [
      ['Type', kindOf(String(s['format']))],
      ['Credit', s['credit'] || '—'],
      ['Schedule', schedule(s, this.times())],
      ['Next run', next(s, this.times()) || '—'],
      ['Live events', s['upcoming'] ?? '—'],
      ['Health, 30 days', s['health'] == null ? '—' : `${s['health']}% of reads worked`],
      ['Last run', last],
      ['Region', s['region'] ?? '—'],
    ];
  });
  protected readonly more = computed(() => {
    const s = this.source()!;
    return [
      ['In the next 7 days', s['upcoming7d'] ?? '—'],
      ['In the next 30 days', s['upcoming30d'] ?? '—'],
      ['Last good data', s.lastSuccess ? this.time()(s.lastSuccess) : '—'],
      ['Next due', s.nextDue ? this.time()(s.nextDue) : '—'],
      ['Format', s['format']],
      ['Time zone', s['zone'] ?? '—'],
      ['Terms', s['terms'] || '—'],
      ['ID', s.id],
    ];
  });
  protected ago(date: unknown) {
    return ago(date, this.times().now);
  }
  protected seconds(a: Attempt) {
    const length = Date.parse(String(a['endedAt'])) - Date.parse(a.startedAt);
    return Number.isFinite(length) ? Math.round(length / 1000) + ' s' : '';
  }
  protected async change(action: 'pause' | 'resume') {
    this.busy.set(true);
    this.said.set('');
    this.problem.set('');
    try {
      await this.api.change(this.source()!.id, action);
      this.said.set(
        action === 'pause'
          ? 'Paused. Oggio will not read it until you resume it.'
          : 'Resumed. Oggio reads it on the next run.',
      );
      this.changed.emit();
    } catch {
      this.problem.set(
        action === 'pause'
          ? 'Couldn’t pause it. Try again.'
          : 'Couldn’t resume it. Open Edit to check its preview.',
      );
    } finally {
      this.busy.set(false);
    }
  }
}
