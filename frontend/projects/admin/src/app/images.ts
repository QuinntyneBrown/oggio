import { NgTemplateOutlet } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  signal,
  viewChild,
  viewChildren,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { EventsReturn } from './events-return';
import { fromEvent, map } from 'rxjs';
import { Alert, Button, Dialog, FormField, Icon, PageHeading, Textarea } from '@oggio/components';
import { Action, AdminApi, failure } from './admin-api';
import { EventTabs } from './event-tabs';
import { EventList } from './catalogue';
import { Feedback } from './feedback';
import { LoadState } from './load-state';
import { GenerateImage } from './generate-image';
import type { AdminEvent, GeneratedOption } from './models';
import { Upload } from './upload';

@Component({
  selector: 'og-images',
  imports: [
    Alert,
    Button,
    Dialog,
    EventTabs,
    FormField,
    GenerateImage,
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
  private readonly returns = inject(EventsReturn);
  /** The Events list as it was left, or the plain list (L2-402). */
  protected readonly back = computed(() => this.returns.link(this.id()));
  private readonly api = inject(AdminApi);
  private readonly injector = inject(Injector);
  private readonly feedback = viewChild.required(Feedback);
  private readonly title = viewChild<ElementRef<HTMLElement>>('title');
  private readonly tiles = viewChildren<ElementRef<HTMLElement>>('tile');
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
  protected readonly generating = signal(false);
  /** Generation shows only where the server has a key for it (L2-363 criterion 1). */
  protected readonly canGenerate = computed(() => !!this.api.session()?.imageGeneration);
  /** The first prompt, for the admin to change (L2-364 criterion 2). */
  protected draft(event: AdminEvent) {
    return `Natural photograph of families at “${event.title}”, at ${event.venue}, children in the foreground, soft daylight, documentary style`;
  }
  protected readonly addGenerated = async (option: GeneratedOption) => {
    this.list.update(await this.api.addGenerated(this.id(), option.id));
    this.generating.set(false);
    this.selected.set(option.id);
    this.feedback().show('Generated image added. Check its alt text.');
  };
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
      const position = this.row()?.event.images.indexOf(image) ?? 0;
      this.list.update(event);
      if (operation === 'delete') {
        this.focusPhoto(event.images[Math.min(position, event.images.length - 1)]?.id);
        this.deleting.set(false);
        this.selected.set(null);
        this.feedback().show(
          'Image deleted.',
          'Undo',
          () => void this.restore(id, image.id),
          60_000,
        );
      } else {
        this.focusPhoto(image.id);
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
      this.focusPhoto(image);
    } catch (error) {
      // Only the admin who deleted the photo can restore it, for one minute.
      const late = error instanceof HttpErrorResponse && error.status === 404;
      this.feedback().error(late ? 'This image can no longer be restored.' : failure(error));
      this.focusPhoto();
    }
  }
  /** The control that was used is disabled or gone, so continue from the photo or the title. */
  protected focusPhoto(id?: string) {
    afterNextRender(
      () => {
        const index = this.row()?.event.images.findIndex((image) => image.id === id) ?? -1;
        const tile = this.tiles()[index];
        if (tile) tile.nativeElement.focus();
        else this.title()?.nativeElement.focus({ preventScroll: true });
      },
      { injector: this.injector },
    );
  }
}
