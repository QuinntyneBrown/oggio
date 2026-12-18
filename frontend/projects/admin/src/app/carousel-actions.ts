import { HttpErrorResponse } from '@angular/common/http';
import { inject, signal } from '@angular/core';
import { Action, AdminApi } from './admin-api';
import { type Question, visibilityMessage } from './carousel-confirm';
import { CarouselsApi, type CarouselList } from './carousels-api';
import { type Feedback } from './feedback';

/** How long the server keeps a deleted carousel. */
const restorable = 60_000;

/** Publish, pause, move, delete and their Undo, for both the list and the editor. */
export class CarouselActions {
  private readonly session = inject(AdminApi).session;
  private readonly api = inject(CarouselsApi);
  private readonly task = new Action();
  readonly busy = this.task.busy;
  readonly question = signal<(Question & { id: string; version: number }) | null>(null);
  /** Why the open dialog's action did not happen. */
  readonly failure = signal('');

  constructor(
    private readonly feedback: () => Feedback,
    /** The list the server now holds. Without one, the view reads it again. */
    private readonly changed: (list?: CarouselList) => void,
  ) {}

  ask(action: Question['action'], id: string, list: CarouselList) {
    const index = list.rows.findIndex((row) => row.id === id);
    this.failure.set('');
    this.question.set({
      action,
      id,
      version: list.version,
      row: list.rows[index],
      position: index + 1,
      total: list.rows.length,
      unfiltered: this.session()?.unfilteredCarousels,
    });
  }

  cancel() {
    if (!this.busy()) this.question.set(null);
  }

  /** Carry out what the open dialog asked. Resolves to the new list when it happened. */
  async confirm() {
    const asked = this.question();
    if (!asked || this.busy()) return;
    let result: CarouselList | undefined;
    await this.task.run(async () => {
      try {
        result =
          asked.action === 'publish'
            ? await this.api.act(asked.id, 'publish', asked.version)
            : await this.api.remove(asked.id, asked.version);
      } catch (error) {
        const refused = error instanceof HttpErrorResponse && error.status === 409;
        if (!refused) {
          this.failure.set(
            `Couldn’t ${asked.action === 'publish' ? 'publish' : 'delete'}. Nothing changed.`,
          );
          this.changed();
          return;
        }
        this.failure.set(error.error?.detail);
        this.question.set(null);
        this.feedback().error(error.error?.detail);
        this.changed();
      }
    });
    if (!result) return;
    this.question.set(null);
    this.changed(result);
    if (asked.action === 'publish')
      this.feedback().show(`${asked.row.title} is live. ${visibilityMessage(asked.unfiltered)}`);
    return { action: asked.action, id: asked.id };
  }

  pause(id: string, title: string, version: number): Promise<void> {
    return this.run(
      () => this.api.act(id, 'pause', version),
      () =>
        this.feedback().show(`${title} is paused.`, 'Undo', () => {
          void this.run(async () => this.api.act(id, 'resume', (await this.api.list()).version));
        }),
      (list) => this.pause(id, title, list.version),
    );
  }

  order(ids: string[], version: number, announce: string, moved: () => void): Promise<void> {
    return this.run(
      () => this.api.order(ids, version),
      () => {
        this.feedback().show(announce);
        moved();
      },
      (list) => this.order(ids, list.version, announce, moved),
    );
  }

  offerRestore(id: string) {
    this.feedback().show(
      'Carousel deleted.',
      'Undo',
      () => void this.run(() => this.api.restore(id)),
      restorable,
    );
  }

  /** A change without a dialog. A failure shows the server's state with a way to try again. */
  private run(
    write: () => Promise<CarouselList>,
    done?: () => void,
    again?: (list: CarouselList) => unknown,
  ): Promise<void> {
    return this.task.run(async () => {
      try {
        this.changed(await write());
        done?.();
      } catch (error) {
        const detail = error instanceof HttpErrorResponse ? error.error?.detail : '';
        this.changed();
        this.feedback().error(
          detail || 'Couldn’t save that change.',
          again && 'Retry',
          again && (async () => again(await this.api.list())),
        );
      }
    });
  }
}
