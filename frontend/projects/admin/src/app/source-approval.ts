import { Component, computed, inject, input, model } from '@angular/core';
import { Icon } from '@oggio/components';
import { AdminApi } from './admin-api';
import type { Mapping, Preview } from './jobs-api';

/** What was checked, and what approving a source does (L2-356 criterion 6). */
@Component({
  selector: 'og-source-approval',
  imports: [Icon],
  templateUrl: './source-approval.html',
  styleUrl: './source-approval.scss',
})
export class SourceApproval {
  readonly mapping = input.required<Mapping>();
  readonly preview = input.required<Preview>();
  readonly permission = model.required<boolean>();
  protected readonly me = inject(AdminApi).session()?.me;
  protected readonly host = computed(() => new URL(this.mapping().url).host);
}
