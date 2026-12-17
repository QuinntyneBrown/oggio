import {
  afterNextRender,
  Component,
  computed,
  inject,
  resource,
  signal,
  viewChild,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Button, Icon, Link, PageHeading, TextField } from '@oggio/components';
import { described, plain } from './collection-words';
import { CollectionsApi, type CollectionRow } from './collections-api';
import { CopyLink } from './copy-link';
import { Feedback } from './feedback';
import { LoadState } from './load-state';
import { NewCollection } from './new-collection';

@Component({
  selector: 'og-collections',
  imports: [
    Button,
    CopyLink,
    Feedback,
    Icon,
    Link,
    LoadState,
    NewCollection,
    PageHeading,
    RouterLink,
    TextField,
  ],
  templateUrl: './collections.html',
  styleUrl: './collections.scss',
})
export class Collections {
  private readonly api = inject(CollectionsApi);
  private readonly router = inject(Router);
  protected readonly dialog = viewChild.required(NewCollection);
  protected readonly source = resource({ loader: () => this.api.list() });
  protected readonly rows = computed(() =>
    this.source.hasValue() ? this.source.value().rows.map(described) : [],
  );
  protected readonly status = signal<CollectionRow['status'] | null>(null);
  protected readonly words = signal('');
  protected readonly filters = computed(() =>
    (
      [
        ['All', null],
        ['Published', 'published'],
        ['Scheduled', 'scheduled'],
        ['Draft', 'draft'],
      ] as const
    ).map(([label, status]) => ({
      label,
      status,
      count: this.rows().filter((row) => !status || row.status === status).length,
    })),
  );
  protected readonly shown = computed(() => {
    const words = plain(this.words()).trim();
    return this.rows().filter(
      (row) => (!this.status() || row.status === this.status()) && plain(row.name).includes(words),
    );
  });
  private readonly feedback = viewChild.required(Feedback);

  constructor() {
    // The editor deletes and comes back here.
    const gone = this.router.currentNavigation()?.extras.info as { deleted?: string } | undefined;
    if (gone?.deleted) afterNextRender(() => this.feedback().show(gone.deleted + ' deleted'));
  }

  protected open(made: CollectionRow) {
    void this.router.navigate(['/collections', made.id]);
  }
}
