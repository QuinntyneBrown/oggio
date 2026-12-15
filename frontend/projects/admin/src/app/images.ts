import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject, input, linkedSignal, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { fromEvent, map } from 'rxjs';
import { Alert, Button, Dialog, FormField, Icon, PageHeading, Textarea } from '@oggio/components';
import { Action, AdminApi, failure } from './admin-api';
import { EventList } from './catalogue';
import { Feedback } from './feedback';
import { LoadState } from './load-state';
import type { AdminEvent } from './models';
import { Upload } from './upload';

@Component({
  selector: 'og-images',
  imports: [
    Alert,
    Button,
    Dialog,
    FormField,
    Icon,
    PageHeading,
    Textarea,
    Upload,
    Feedback,
    LoadState,
    RouterLink,
    NgTemplateOutlet,
  ],
  templateUrl: './images.html',
  styleUrl: './images.scss',
})
export class Images {
  readonly id = input.required<string>();
  private readonly api = inject(AdminApi);
  private readonly feedback = viewChild.required(Feedback);
  private readonly desktop = matchMedia('(min-width:62rem)');
  protected readonly wide = toSignal(
    fromEvent<MediaQueryListEvent>(this.desktop, 'change').pipe(map((e) => e.matches)),
    { initialValue: this.desktop.matches },
  );
  protected readonly list = new EventList();
  protected readonly row = computed(() =>
    this.list.rows().find((row) => row.event.id === this.id()),
  );
  protected readonly selected = linkedSignal<string, string | null>({
    source: this.id,
    computation: () => null,
  });
  protected readonly image = computed(() =>
    this.row()?.event.images.find((image) => image.id === this.selected()),
  );
  protected readonly cover = computed(() => this.row()?.cover?.id === this.selected());
  protected readonly alt = linkedSignal(() => this.image()?.alt ?? '');
  protected readonly dirty = computed(() => this.alt().trim() !== this.image()?.alt);
  protected readonly protectedCover = computed(
    () =>
      this.cover() &&
      this.row()?.live &&
      !this.row()?.event.images.some((image) => image.id !== this.selected() && image.alt.trim()),
  );
  protected readonly upload = signal(false);
  protected readonly deleting = signal(false);
  protected readonly task = new Action();

  protected select(id: string | null) {
    if (this.task.busy()) return;
    this.task.error.set('');
    this.selected.set(id === this.selected() ? null : id);
  }
  protected change(operation: 'alt' | 'cover' | 'delete') {
    const image = this.image(),
      id = this.id();
    if (!image) return;
    const alt = this.alt().trim();
    return this.task.run(async () => {
      let event: AdminEvent;
      switch (operation) {
        case 'alt':
          event = await this.api.alt(id, image.id, alt);
          break;
        case 'cover':
          event = await this.api.cover(id, image.id);
          break;
        case 'delete':
          event = await this.api.remove(id, image.id);
          break;
      }
      this.list.update(event);
      if (operation === 'delete') {
        this.deleting.set(false);
        this.selected.set(null);
        this.feedback().show(
          'Image deleted.',
          'Undo',
          () => void this.restore(id, image.id),
          60_000,
        );
      } else {
        if (!this.wide()) this.selected.set(null);
        this.feedback().show(operation === 'alt' ? 'Alt text saved.' : 'New cover set.');
      }
    });
  }
  protected added(count: number) {
    this.feedback().show(count + (count === 1 ? ' image added.' : ' images added.'));
  }
  private async restore(event: string, image: string) {
    try {
      this.list.update(await this.api.restore(event, image));
      this.feedback().show('Image restored.');
    } catch (error) {
      this.feedback().error(failure(error));
    }
  }
}
