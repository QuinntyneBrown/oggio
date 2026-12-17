import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, resource } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Icon, Link, PageHeading } from '@oggio/components';
import { described } from './collection-words';
import { CollectionsApi } from './collections-api';
import { CopyLink } from './copy-link';
import { Feedback } from './feedback';
import { LoadState } from './load-state';

/** One collection: what it is and where it lives (L2-326 criterion 1). */
@Component({
  selector: 'og-collection',
  imports: [CopyLink, Feedback, Icon, Link, LoadState, PageHeading, RouterLink],
  templateUrl: './collection.html',
  styleUrl: './collection.scss',
})
export class Collection {
  private readonly api = inject(CollectionsApi);
  readonly id = input.required<string>();
  protected readonly source = resource({
    params: () => this.id(),
    loader: ({ params }) => this.api.get(params),
  });
  protected readonly item = computed(() =>
    this.source.hasValue() ? described(this.source.value()) : null,
  );
  protected readonly gone = computed(() => {
    const error = this.source.error();
    return ((error?.cause ?? error) as HttpErrorResponse | undefined)?.status === 404;
  });
}
