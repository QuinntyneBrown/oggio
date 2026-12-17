import { Component, inject, resource, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button, Dialog, Icon, PageHeading } from '@oggio/components';
import { ImportsApi, importsRoot } from './imports-api';
import { LoadState } from './load-state';

@Component({
  selector: 'og-import-events',
  imports: [Button, Dialog, Icon, PageHeading, RouterLink, LoadState],
  templateUrl: './import-events.html',
  styleUrl: './import-events.scss',
})
export class ImportEvents {
  private readonly api = inject(ImportsApi);
  protected readonly options = resource({ loader: () => this.api.options() });
  protected readonly template = importsRoot + '/template';
  protected readonly format = signal(false);
  /** L2-265: every fresh visit starts with drafts. */
  protected readonly destination = signal<'drafts' | 'live'>('drafts');
}
