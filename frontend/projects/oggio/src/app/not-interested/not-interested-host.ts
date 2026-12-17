import { afterNextRender, Component, inject, Injector, Service, signal } from '@angular/core';
import {
  PersonalisationClient,
  type NotInterestedReason,
  type NotInterestedReasons,
} from '@oggio/api';
import { NotInterestedSheet, Toast, type NotInterestedOpener } from '@oggio/components';
import { Destination } from '@oggio/components';

/** The page's one "Not interested" sheet and its toast (L2-311, L2-312). */
@Service()
export class NotInterested implements NotInterestedOpener {
  private readonly api = inject(PersonalisationClient);
  private readonly injector = inject(Injector);
  readonly sheetOpen = signal(false);
  /** The sheet joins the page when it is first asked for, so no other page carries a second dialog. */
  readonly asked = signal(false);
  readonly reasons = signal<NotInterestedReasons | undefined>(undefined);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly toast = signal('');
  readonly toastOpen = signal(false);
  readonly restored = signal(false);
  readonly undoFailed = signal(false);
  private eventId = '';
  private returnFocus?: HTMLElement;
  private list?: HTMLElement | null;

  open(eventId: string, returnFocus: HTMLElement) {
    this.restored.set(false);
    this.toastOpen.set(false);
    this.eventId = eventId;
    this.returnFocus = returnFocus;
    this.list = returnFocus.closest('section');
    this.reasons.set(undefined);
    this.error.set('');
    this.asked.set(true);
    this.sheetOpen.set(true);
    this.api.reasons(eventId).then(
      (reasons) => {
        if (this.eventId === eventId) this.reasons.set(reasons);
      },
      () => {
        if (this.eventId === eventId)
          this.error.set('We couldn’t load this event. Try again later.');
      },
    );
  }

  async hide(reason: NotInterestedReason) {
    this.busy.set(true);
    this.error.set('');
    try {
      const answer = await this.api.notInterested(this.eventId, reason);
      this.sheetOpen.set(false);
      this.toast.set(answer.message);
      this.undoFailed.set(false);
      this.toastOpen.set(true);
      // The sheet gives focus back to the card's button. When the card has gone, focus stays on the
      // closed sheet's hidden button until the browser's next frame, and then goes to the body.
      afterNextRender(
        {
          read: () => {
            const active = document.activeElement;
            if (!active || active === document.body || !active.checkVisibility()) this.closed();
          },
        },
        { injector: this.injector },
      );
    } catch {
      this.error.set('We couldn’t hide this. Try again.');
    } finally {
      this.busy.set(false);
    }
  }

  async undo() {
    try {
      await this.api.undo();
      this.restored.set(true);
    } catch {
      // A later change has replaced what Undo would restore, or the request failed.
      this.undoFailed.set(true);
    }
  }

  /** The card that opened the sheet may have gone. Focus its list's heading if so. */
  closed() {
    const target = this.returnFocus;
    if (target?.isConnected) target.focus();
    else if (this.list?.isConnected && this.list.querySelector('h2[tabindex]'))
      this.list.querySelector<HTMLElement>('h2[tabindex]')!.focus({ preventScroll: true });
    else document.querySelector<HTMLElement>('main h1, main h2')?.focus();
  }
}

@Component({
  selector: 'og-not-interested-host',
  imports: [Destination, NotInterestedSheet, Toast],
  template: `
    @if (state.asked()) {
      <og-not-interested-sheet
        [open]="state.sheetOpen()"
        (openChange)="change($event)"
        [reasons]="state.reasons()"
        [busy]="state.busy()"
        [error]="state.error()"
        (hide)="state.hide($event)"
      />
    }
    @if (state.toastOpen()) {
      <og-toast tone="success" action="Undo" [(open)]="state.toastOpen" (activated)="state.undo()">
        {{ state.toast() }} <a ogDestination="/personalisation">Personalisation</a>
      </og-toast>
    }
    @if (state.restored()) {
      <og-toast tone="success" [(open)]="state.restored">Personalisation restored.</og-toast>
    }
    @if (state.undoFailed()) {
      <og-toast tone="danger" [(open)]="state.undoFailed">
        Couldn’t undo. Your latest change is kept.
      </og-toast>
    }
  `,
})
export class NotInterestedHost {
  protected readonly state = inject(NotInterested);

  protected change(open: boolean) {
    this.state.sheetOpen.set(open);
    if (!open) queueMicrotask(() => this.state.closed());
  }
}
