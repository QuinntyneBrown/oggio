import { Component, computed, inject, resource, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button, Dialog, Icon, PageHeading } from '@oggio/components';
import { ImportsApi, importsRoot } from './imports-api';
import { ImportHistory } from './import-history';
import { ImportUpload } from './import-upload';
import { LoadState } from './load-state';

@Component({
  selector: 'og-import-events',
  imports: [Button, Dialog, Icon, PageHeading, RouterLink, LoadState, ImportHistory, ImportUpload],
  templateUrl: './import-events.html',
  styleUrl: './import-events.scss',
})
export class ImportEvents {
  private readonly api = inject(ImportsApi);
  protected readonly options = resource({ loader: () => this.api.options() });
  protected readonly template = importsRoot + '/template';
  protected readonly format = signal(false);
  private readonly upload = viewChild(ImportUpload);
  /** The destination is fixed once a file is on its way. */
  protected readonly locked = computed(() =>
    ['transfer', 'checking', 'ready', 'lost'].includes(this.upload()?.phase() ?? ''),
  );
  /** One card stands for a file on its way (L2-276). */
  protected readonly flying = computed(() =>
    ['transfer', 'checking', 'lost'].includes(this.upload()?.phase() ?? ''),
  );
  /** L2-265: every fresh visit starts with drafts. */
  protected readonly destination = signal<'drafts' | 'live'>('drafts');
}
