import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  model,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Button, Dialog, Icon } from '@oggio/components';
import { AdminApi, failure } from './admin-api';
import type { AdminEvent } from './models';

interface QueuedImage {
  file: File;
  preview: string;
  error: string;
  percent: number;
  ready: boolean;
  /** The server did not accept the photo. Local checks need a different file instead. */
  failed: boolean;
}

export function fileError(file: File) {
  if (file.size > 8 * 1024 * 1024) return 'Too large. Keep it under 8 MB.';
  if (!file.size || !['image/jpeg', 'image/png'].includes(file.type)) return 'Choose a JPG or PNG.';
  return '';
}

@Component({
  selector: 'og-upload',
  imports: [Button, Dialog, Icon],
  templateUrl: './upload.html',
  styleUrl: './upload.scss',
})
export class Upload {
  private readonly api = inject(AdminApi);
  private readonly injector = inject(Injector);
  private readonly list = viewChild.required<ElementRef<HTMLElement>>('list');
  readonly eventId = input.required<string>();
  readonly open = model(false);
  /** Offers a way to the generate dialog while no photo is chosen (L2-364 criterion 1). */
  readonly canGenerate = input(false);
  readonly generate = output<void>();
  readonly updated = output<AdminEvent>();
  readonly added = output<number>();
  protected readonly busy = signal(false);
  protected readonly queue = signal<QueuedImage[]>([]);
  /** One line per result. Assistive technology reads each addition once. */
  protected readonly results = signal<string[]>([]);
  protected readonly ready = computed(() =>
    this.queue().filter((item) => item.ready && !item.error && item.percent < 100),
  );
  protected readonly complete = computed(
    () => this.queue().filter((item) => item.percent === 100).length,
  );
  protected readonly validating = computed(() =>
    this.queue().some((item) => !item.ready && !item.error),
  );

  drop(e: DragEvent) {
    e.preventDefault();
    if (this.busy() || !e.dataTransfer?.files.length) return;
    this.open.set(true);
    this.add(e.dataTransfer.files);
  }
  protected add(files: FileList | null) {
    if (!files || this.busy()) return;
    for (const file of Array.from(files)) {
      const error = fileError(file);
      this.queue.update((items) => [
        ...items,
        {
          file,
          preview: error ? '' : URL.createObjectURL(file),
          error,
          percent: 0,
          ready: false,
          failed: false,
        },
      ]);
      if (error) this.announce(file.name + ': ' + error);
    }
  }
  protected check(item: QueuedImage, img: HTMLImageElement) {
    const width = img.naturalWidth,
      height = img.naturalHeight;
    if (width < 1600 || width <= height)
      this.reject(item, 'Use a landscape image at least 1600 px wide.');
    else if (width * height > 24000000) this.reject(item, 'Choose a photo up to 24 megapixels.');
    else this.update(item, { ready: true });
  }
  protected reject(item: QueuedImage, error: string, changes: Partial<QueuedImage> = {}) {
    this.update(item, { ...changes, error });
    this.announce(item.file.name + ': ' + error);
  }
  private announce(result: string) {
    this.results.update((results) => [...results, result]);
  }
  private update(item: QueuedImage, changes: Partial<QueuedImage>) {
    this.queue.update((items) =>
      items.map((i) => (i.file === item.file ? { ...i, ...changes } : i)),
    );
  }
  protected async retry(item: QueuedImage, button: Button) {
    if (this.busy()) return;
    this.update(item, { error: '', percent: 0 });
    await this.save([item]);
    if (!this.open()) return;
    // The button is disabled during the upload and goes away once the photo is added.
    const failed = this.queue().some((i) => i.file === item.file && i.failed);
    afterNextRender(() => (failed ? button : this.list().nativeElement).focus(), {
      injector: this.injector,
    });
  }
  protected async save(items = this.ready()) {
    if (this.busy()) return;
    this.busy.set(true);
    try {
      for (const item of items) {
        try {
          const event = await this.api.upload(this.eventId(), item.file, (percent) =>
            this.update(item, { percent }),
          );
          this.update(item, { percent: 100, failed: false });
          this.announce(item.file.name + ' added.');
          this.updated.emit(event);
        } catch (error) {
          this.reject(item, failure(error), { failed: true });
        }
      }
    } finally {
      this.busy.set(false);
    }
    if (this.queue().every((i) => i.percent === 100)) this.close();
  }
  protected remove(item: QueuedImage) {
    if (item.preview) URL.revokeObjectURL(item.preview);
    this.queue.update((items) => items.filter((i) => i.file !== item.file));
  }
  protected close() {
    const count = this.complete();
    if (count) this.added.emit(count);
    this.clear();
    this.open.set(false);
  }
  private clear() {
    for (const item of this.queue()) if (item.preview) URL.revokeObjectURL(item.preview);
    this.queue.set([]);
    this.results.set([]);
  }
  ngOnDestroy() {
    this.clear();
  }
}
