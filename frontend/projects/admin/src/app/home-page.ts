import { Component, computed, linkedSignal, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BrandMark, Button, Icon, PageHeading, TextField } from '@oggio/components';
import { EventList } from './catalogue';
import { LoadState } from './load-state';
import { Feedback } from './feedback';
import { Publish } from './publish';
import type { eventRow } from './models';

@Component({
  selector: 'og-home-page',
  imports: [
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
  private readonly feedback = viewChild.required(Feedback);
  protected readonly list = new EventList();
  protected readonly picked = linkedSignal(() => this.list.home());
  protected readonly changed = computed(
    () => this.picked()?.event.id !== this.list.home()?.event.id,
  );
  protected readonly pending = signal<ReturnType<typeof eventRow> | null>(null);
  protected readonly phone = signal(false);
  protected readonly ready = computed(() => this.list.rows().filter((row) => !row.reason).length);
  protected readonly limit = linkedSignal({ source: this.list.matches, computation: () => 20 });
  protected readonly visible = computed(() => this.list.matches().slice(0, this.limit()));
  protected more() {
    this.limit.update((n) => n + 20);
  }
  protected updated(title: string) {
    this.feedback().show('Home page updated. Visitors see ' + title + ' now.');
  }
}
