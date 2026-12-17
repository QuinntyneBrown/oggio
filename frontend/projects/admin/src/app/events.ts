import { Component, computed, inject, linkedSignal, signal, viewChild } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  Announcement,
  Button,
  Icon,
  Menu,
  PageHeading,
  ScoreBadge,
  Tabs,
  TextField,
} from '@oggio/components';
import { EventList, eventsFound } from './catalogue';
import { LoadState } from './load-state';
import { Feedback } from './feedback';
import { Publish } from './publish';
import type { eventRow } from './models';

@Component({
  selector: 'og-events',
  imports: [
    Announcement,
    Button,
    Icon,
    LoadState,
    Menu,
    PageHeading,
    ScoreBadge,
    Tabs,
    TextField,
    Feedback,
    Publish,
    RouterLink,
  ],
  templateUrl: './events.html',
  styleUrl: './events.scss',
})
export class Events {
  private readonly router = inject(Router);
  private readonly feedback = viewChild.required(Feedback);
  private readonly params = inject(ActivatedRoute).snapshot.queryParamMap;
  protected readonly run = this.params.get('run');
  protected readonly source = this.params.get('source');
  protected readonly list = new EventList(
    this.run ? { run: this.run, ...(this.source ? { source: this.source } : {}) } : {},
  );
  // A collection links to the events it leaves out for want of a picture.
  protected readonly filter = signal(this.params.get('show') === 'needs-images' ? 1 : 0);
  protected readonly pending = signal<ReturnType<typeof eventRow> | null>(null);
  protected readonly filters = computed(() => {
    const rows = this.list.rows();
    // Until the list is here, a count of 0 would be a guess.
    const known = this.list.source.hasValue();
    const count = (has: (row: ReturnType<typeof eventRow>) => unknown) =>
      known ? rows.filter(has).length : undefined;
    return [
      { label: 'All', count: count(() => true) },
      { label: 'Needs images', count: count((row) => row.issue) },
      { label: 'Score review', count: count((row) => row.score.proposed !== null) },
      { label: 'Drafts', count: count((row) => !row.event.published) },
    ];
  });
  protected readonly results = computed(() => {
    const rows = this.list.matches();
    switch (this.filter()) {
      case 1:
        return rows.filter((row) => row.issue);
      case 2:
        return rows.filter((row) => row.score.proposed !== null);
      case 3:
        return rows.filter((row) => !row.event.published);
      default:
        return rows;
    }
  });
  /** What a search or filter found. The first list is not a result, so it says nothing. */
  protected readonly found = computed(() =>
    this.list.query() || this.filter() ? eventsFound(this.results().length) : '',
  );
  protected readonly limit = linkedSignal({ source: this.results, computation: () => 30 });
  protected readonly visible = computed(() => this.results().slice(0, this.limit()));
  protected more() {
    this.limit.update((count) => count + 30);
  }
  protected clear() {
    this.list.query.set('');
    this.filter.set(0);
  }
  protected choose(row: ReturnType<typeof eventRow>, action: number) {
    const view = (['images', 'score', 'details'] as const)[action];
    if (view) void this.router.navigate(['/events', row.event.id, view]);
    else this.pending.set(row);
  }
  protected updated() {
    this.feedback().show(
      'Home page updated. Visitors see the new event now.',
      'View',
      () => void this.router.navigateByUrl('/home-page'),
    );
  }
}
