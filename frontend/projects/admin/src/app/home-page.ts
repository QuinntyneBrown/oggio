import { EventPicker } from './event-picker';
import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  linkedSignal,
  signal,
  viewChild,
  viewChildren,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { Announcement, BrandMark, Button, Icon, PageHeading, TextField } from '@oggio/components';
import { EventList, eventsFound } from './catalogue';
import { LoadState } from './load-state';
import { Feedback } from './feedback';
import { Publish } from './publish';
import type { eventRow } from './models';

@Component({
  selector: 'og-home-page',
  imports: [
    EventPicker,
    Announcement,
    BrandMark,
    Button,
    Icon,
    PageHeading,
    TextField,
    RouterLink,
    LoadState,
    Feedback,
    Publish,
  ],
  templateUrl: './home-page.html',
  styleUrl: './home-page.scss',
})
export class HomePage {
  private readonly injector = inject(Injector);
  private readonly title = viewChild.required<ElementRef<HTMLElement>>('title');
  private readonly choices = viewChildren<ElementRef<HTMLInputElement>>('choice');
  private readonly feedback = viewChild.required(Feedback);
  protected readonly list = new EventList();
  protected readonly picked = linkedSignal(() => this.list.home());
  protected readonly changed = computed(
    () => this.picked()?.event.id !== this.list.home()?.event.id,
  );
  protected readonly pending = signal<ReturnType<typeof eventRow> | null>(null);
  protected readonly phone = signal(false);
  protected readonly ready = computed(() => this.list.rows().filter((row) => !row.reason).length);
  protected readonly found = computed(() =>
    this.list.query() ? eventsFound(this.list.matches().length) : '',
  );
  protected readonly limit = linkedSignal({ source: this.list.matches, computation: () => 20 });
  protected readonly visible = computed(() => this.list.matches().slice(0, this.limit()));
  protected preview(id: string) {
    const row = this.list.rows().find((item) => item.event.id === id);
    if (row && !row.reason) this.picked.set(row);
  }
  protected more() {
    this.limit.update((n) => n + 20);
  }
  protected discard() {
    this.picked.set(this.list.home());
    this.focusPick();
  }
  /** The bar with the button that was used is gone, so continue from the live choice. */
  private focusPick() {
    afterNextRender(
      () => {
        const id = this.picked()?.event.id;
        const at = this.visible().findIndex((row) => row.event.id === id);
        const choice = this.choices()[at] ?? this.title();
        choice.nativeElement.focus();
      },
      { injector: this.injector },
    );
  }
  protected updated(title: string) {
    this.focusPick();
    this.feedback().show('Home page updated. Visitors see ' + title + ' now.');
  }
}
