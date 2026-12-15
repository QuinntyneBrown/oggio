import { Component, computed, inject, input, model, output, signal } from '@angular/core';
import { Button, Dialog, Icon } from '@oggio/components';
import { AdminApi, failure } from './admin-api';
import type { AdminEvent } from './models';

interface QueuedImage {
  file: File;
  preview: string;
  error: string;
  percent: number;
  ready: boolean;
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
  readonly eventId = input.required<string>();
  readonly open = model(false);
  readonly updated = output<AdminEvent>();
  readonly added = output<number>();
  protected readonly busy = signal(false);
  protected readonly queue = signal<QueuedImage[]>([]);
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
        { file, preview: error ? '' : URL.createObjectURL(file), error, percent: 0, ready: false },
      ]);
    }
  }
  protected check(item: QueuedImage, img: HTMLImageElement) {
    const width = img.naturalWidth,
      height = img.naturalHeight;
    this.update(item, {
      ready: true,
      error:
        width < 1600 || width <= height
          ? 'Use a landscape image at least 1600 px wide.'
          : width * height > 24000000
            ? 'Choose a photo up to 24 megapixels.'
            : '',
    });
  }
  protected update(item: QueuedImage, changes: Partial<QueuedImage>) {
    this.queue.update((items) =>
      items.map((i) => (i.file === item.file ? { ...i, ...changes } : i)),
    );
  }
  protected async save() {
    if (this.busy() || this.validating()) return;
    this.busy.set(true);
    try {
      for (const item of this.ready()) {
        try {
          const event = await this.api.upload(this.eventId(), item.file, (percent) =>
            this.update(item, { percent }),
          );
          this.update(item, { percent: 100 });
          this.updated.emit(event);
        } catch (error) {
          this.update(item, { error: failure(error) });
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
  }
  ngOnDestroy() {
    this.clear();
  }
}
