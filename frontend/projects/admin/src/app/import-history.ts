import {
  Component,
  computed,
  type ElementRef,
  inject,
  linkedSignal,
  resource,
  signal,
  viewChild,
} from '@angular/core';
import { Announcement, Button, Icon, Select, Skeleton, TextField } from '@oggio/components';
import { ImportsApi, type PastUpload, type UploadPage } from './imports-api';
import { fileSize, uploadedAt } from './import-words';

const pageSize = 6;
const pause = 250;
/** A page, and whether a search or a status narrowed it. */
type Shown = UploadPage & { narrowed: boolean };

/** Every admin's uploads, searched and paged by the server (L2-274). */
@Component({
  selector: 'og-import-history',
  imports: [Announcement, Button, Icon, Select, Skeleton, TextField],
  templateUrl: './import-history.html',
  styleUrl: './import-history.scss',
})
export class ImportHistory {
  private readonly api = inject(ImportsApi);
  private readonly search = viewChild<ElementRef<HTMLElement>>('search');
  protected readonly statuses = [
    { value: '', label: 'All statuses' },
    { value: 'accepted', label: 'Accepted' },
    { value: 'unfinished', label: 'Unfinished' },
    { value: 'cancelled', label: 'Cancelled' },
  ];
  protected readonly words = signal('');
  protected readonly status = signal('');
  /** A new search or status starts again from the first page. */
  protected readonly page = linkedSignal({
    source: () => this.words() + '\n' + this.status(),
    computation: () => 1,
  });
  private typed = '';
  protected readonly source = resource({
    params: () => ({ words: this.words().trim(), status: this.status(), page: this.page() }),
    loader: async ({ params, abortSignal }) => {
      // Wait for a pause in the typing. A later request replaces this one.
      if (params.words !== this.typed) await new Promise((done) => setTimeout(done, pause));
      if (abortSignal.aborted) throw new DOMException('Replaced', 'AbortError');
      this.typed = params.words;
      const page = await this.api.history(params.words, params.status, params.page);
      return { ...page, narrowed: !!params.words || !!params.status };
    },
  });
  /** The last page stays on screen while the next one loads. */
  protected readonly shown = linkedSignal<Shown | undefined, Shown | undefined>({
    source: () => (this.source.hasValue() ? this.source.value() : undefined),
    computation: (now, before) => now ?? before?.value,
  });
  protected readonly first = computed(() => (this.shown()!.number - 1) * pageSize + 1);
  protected readonly last = computed(() => this.first() + this.shown()!.items.length - 1);
  protected readonly pages = computed(() => Math.ceil(this.shown()!.total / pageSize));
  protected readonly found = computed(() => {
    const total = this.shown()?.total;
    return this.shown()?.narrowed && !this.source.isLoading() && total !== undefined
      ? total === 1
        ? '1 upload found'
        : `${total} uploads found`
      : '';
  });
  protected readonly size = fileSize;
  protected readonly when = (at: string) => uploadedAt(at);

  reload() {
    this.source.reload();
  }
  protected outcome(item: PastUpload) {
    return { Checked: 'Accepted', Cancelled: 'Cancelled', Uploading: 'Unfinished' }[item.status];
  }
  protected turn(by: number) {
    this.page.set(this.shown()!.number + by);
  }
  protected clear() {
    this.words.set('');
    this.status.set('');
    this.search()?.nativeElement.querySelector('input')?.focus();
  }
}
