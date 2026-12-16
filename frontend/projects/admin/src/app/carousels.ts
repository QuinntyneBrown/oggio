import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  resource,
  signal,
  viewChild,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Icon, Menu, PageHeading, Tabs, type MenuItem } from '@oggio/components';
import { CarouselActions } from './carousel-actions';
import { CarouselConfirm } from './carousel-confirm';
import { CarouselsApi, kinds, rules, signals, type CarouselRow } from './carousels-api';
import { Feedback } from './feedback';
import { LoadState } from './load-state';

@Component({
  imports: [CarouselConfirm, Feedback, Icon, LoadState, Menu, PageHeading, RouterLink, Tabs],
  selector: 'og-carousels',
  styleUrl: './carousels.scss',
  templateUrl: './carousels.html',
})
export class Carousels {
  private readonly api = inject(CarouselsApi);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly feedback = viewChild.required(Feedback);
  private dragged = '';
  protected readonly source = resource({ loader: () => this.api.list() });
  protected readonly filter = signal(0);
  protected readonly kinds = kinds;
  protected readonly statuses = { draft: 'Draft', live: 'Live', paused: 'Paused' };
  private readonly rows = computed(() =>
    this.source.hasValue()
      ? this.source.value().rows.map((row, i) => ({
          ...row,
          position: i + 1,
          fill: filledBy(row),
          actions: menu(row, i, this.source.value()!.rows.length),
        }))
      : [],
  );
  protected readonly filters = computed(() => {
    const all = this.rows();
    return [
      { label: 'All', rows: all },
      { label: 'Live', rows: all.filter((row) => row.status === 'live') },
      { label: 'Drafts', rows: all.filter((row) => row.status === 'draft') },
      { label: 'Suggested', rows: [] },
    ].map((item) => ({ ...item, count: item.rows.length }));
  });
  protected readonly actions = new CarouselActions(
    () => this.feedback(),
    (list) => (list ? this.source.set(list) : this.source.reload()),
  );

  constructor() {
    // The editor deletes and comes back here, where Undo can put the row back in view.
    const deleted = this.router.currentNavigation()?.extras.info as { deleted?: string };
    if (deleted?.deleted) afterNextRender(() => this.actions.offerRestore(deleted.deleted!));
  }

  protected choose(id: string, item: MenuItem) {
    const list = this.source.value();
    if (!list || this.actions.busy()) return;
    const index = list.rows.findIndex((row) => row.id === id);
    switch (item.label) {
      case 'Edit':
        return void this.router.navigate(['/carousels', id]);
      case 'Move up':
        return this.move(id, index - 1);
      case 'Move down':
        return this.move(id, index + 1);
      case 'Publish':
        return this.actions.ask('publish', id, list);
      case 'Pause':
        return void this.actions.pause(id, list.rows[index].title, list.version);
      case 'Delete':
        return this.actions.ask('delete', id, list);
    }
  }

  protected async confirm() {
    const done = await this.actions.confirm();
    if (done?.action === 'delete') this.actions.offerRestore(done.id);
  }

  protected drag(event: DragEvent, id: string) {
    this.dragged = id;
    event.dataTransfer?.setData('text/plain', id);
    const row = (event.target as Element).closest('li');
    if (row) event.dataTransfer?.setDragImage(row, 0, 0);
  }

  protected drop(event: DragEvent, onto: string) {
    if (!this.dragged) return;
    event.preventDefault();
    const rows = this.source.value()?.rows ?? [];
    if (this.dragged !== onto)
      this.move(
        this.dragged,
        rows.findIndex((row) => row.id === onto),
      );
    this.dragged = '';
  }

  private move(id: string, to: number) {
    const list = this.source.value()!;
    const ids = list.rows.map((row) => row.id);
    const [moved] = ids.splice(ids.indexOf(id), 1);
    ids.splice(to, 0, moved);
    const title = list.rows.find((row) => row.id === id)!.title;
    void this.actions.order(ids, list.version, `${title}, now ${to + 1} of ${ids.length}`, () =>
      // Moving a row moves its elements, so give its menu button the focus again.
      afterNextRender(
        () => this.host.querySelector<HTMLElement>(`[data-id="${id}"] og-menu button`)?.focus(),
        { injector: this.injector },
      ),
    );
  }
}

function menu(row: CarouselRow, index: number, total: number): MenuItem[] {
  return [
    { label: 'Edit', icon: 'pencil' as const },
    ...(index ? [{ label: 'Move up' }] : []),
    ...(index < total - 1 ? [{ label: 'Move down' }] : []),
    { label: row.status === 'live' ? 'Pause' : 'Publish' },
    { label: 'Delete', danger: true },
  ];
}

function filledBy(row: CarouselRow) {
  if (row.rule) return 'Rule: ' + rules[row.rule];
  if (row.signal) return 'Signal: ' + signals[row.signal];
  return row.eventCount === 1 ? '1 event' : row.eventCount + ' events';
}
