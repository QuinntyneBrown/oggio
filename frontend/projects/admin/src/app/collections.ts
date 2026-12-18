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
  protected readonly lead = resource({ loader: () => this.api.featured() });
  protected readonly leadNote = signal('');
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

  protected readonly live = computed(() => this.rows().filter((row) => row.status === 'published'));

  /** The published ones after the lead, in the order the page shows them (L2-384 criterion 8). */
  protected readonly others = computed(() => {
    const lead = this.sent()?.slug ?? (this.lead.hasValue() ? this.lead.value().slug : null);
    const order = this.sent()?.order ?? (this.lead.hasValue() ? this.lead.value().order : []);
    const at = (slug: string) => (order.includes(slug) ? order.indexOf(slug) : order.length);
    return this.live()
      .filter((row) => row.slug !== lead)
      .map((row, n) => ({ row, n }))
      .sort((a, b) => at(a.row.slug) - at(b.row.slug) || a.n - b.n)
      .map((item) => item.row);
  });
  private readonly sent = signal<{ slug: string | null; order: string[] } | null>(null);

  protected async move(slug: string, by: number) {
    const slugs = this.others().map((row) => row.slug);
    const from = slugs.indexOf(slug);
    const to = from + by;
    if (from < 0 || to < 0 || to >= slugs.length) return;
    [slugs[from], slugs[to]] = [slugs[to], slugs[from]];
    this.leadNote.set('');
    try {
      const lead = this.sent()?.slug ?? (this.lead.hasValue() ? this.lead.value().slug : null);
      this.sent.set(await this.api.setOrder(lead, slugs));
      this.leadNote.set('The order is saved.');
    } catch {
      this.leadNote.set('Couldn’t save. Nothing was changed. Try again.');
    }
  }

  protected async choose(slug: string) {
    this.leadNote.set('');
    try {
      const saved = await this.api.setFeatured(slug || null);
      this.sent.set({
        slug: saved.slug ?? (slug || null),
        order: this.sent()?.order ?? (this.lead.hasValue() ? this.lead.value().order : []),
      });
      this.leadNote.set(
        slug ? 'Now leads the Collections page.' : 'The newest collection leads the page.',
      );
    } catch {
      this.leadNote.set('Couldn’t save. Nothing was changed. Try again.');
      this.lead.reload();
    }
  }

  protected open(made: CollectionRow) {
    void this.router.navigate(['/collections', made.id]);
  }
}
