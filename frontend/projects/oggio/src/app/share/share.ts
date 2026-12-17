import { HttpErrorResponse } from '@angular/common/http';
import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  signal,
  viewChild,
} from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import {
  noteProblem,
  SharingClient,
  type SharedEvent,
  type ShareKind,
  type ShareRequest,
} from '@oggio/api';
import {
  Alert,
  Button,
  Destination,
  FormField,
  Icon,
  Link,
  PageHeading,
  Skeleton,
  Textarea,
  Toast,
} from '@oggio/components';
import { ShareList } from './share-list';
import { SharePeople } from './share-people';
import { SharePreview } from './share-preview';
import { shareReturn } from './share-return';

/** L2-285 to L2-288, L2-292: pick people, add a note and share one event. */
@Component({
  selector: 'og-share',
  imports: [
    Alert,
    Button,
    Destination,
    FormField,
    Icon,
    Link,
    PageHeading,
    SharePeople,
    SharePreview,
    Skeleton,
    Textarea,
    Toast,
  ],
  providers: [ShareList],
  templateUrl: './share.html',
  styleUrl: './share.scss',
})
export class SharePage {
  private readonly client = inject(SharingClient);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly route = inject(ActivatedRoute).snapshot.paramMap;
  private readonly kind = this.route.get('kind') as ShareKind;
  private readonly id = this.route.get('id')!;
  protected readonly back = shareReturn();
  protected readonly list = inject(ShareList);
  private readonly heading = viewChild<unknown, ElementRef<HTMLElement>>(PageHeading, {
    read: ElementRef,
  });
  private readonly noteBox = viewChild(Textarea);

  protected readonly event = signal<SharedEvent | undefined>(undefined);
  /** Why there is nothing to share, in the server's words. */
  protected readonly gone = signal('');
  protected readonly unread = signal(false);
  protected readonly sending = signal(false);
  /** The names it went to, once it has. */
  protected readonly sent = signal('');
  protected readonly problem = signal<{ title: string; text: string } | undefined>(undefined);
  protected readonly note = signal('');
  protected readonly noteError = signal('');
  protected readonly removed = signal<{ name: string; undo: () => Promise<void> } | undefined>(
    undefined,
  );
  /** The last request and its key. Repeating it exactly is safe, even if the first answer was lost. */
  private last?: { body: string; key: string };

  protected readonly names = computed(() => {
    const all = this.list.chosen().map((x) => x.name);
    return all.length < 2 ? (all[0] ?? '') : all.slice(0, -1).join(', ') + ' and ' + all.at(-1);
  });
  protected readonly label = computed(() => {
    const count = this.list.chosen().length;
    if (this.sending()) return 'Sending…';
    return count
      ? `Share with ${count} ${count === 1 ? 'person' : 'people'}`
      : 'Pick someone to share with';
  });

  constructor() {
    void this.read();
  }

  protected async read() {
    this.unread.set(false);
    try {
      const [event] = await Promise.all([this.client.event(this.kind, this.id), this.list.load()]);
      this.event.set(event);
    } catch (error) {
      if (!this.over(error)) this.unread.set(true);
    }
  }

  protected write(note: string) {
    this.note.set(note);
    this.noteError.set('');
  }

  protected async send() {
    const chosen = this.list.chosen();
    const note = this.note().trim();
    if (this.sending() || !chosen.length) return;
    this.problem.set(undefined);
    this.noteError.set(noteProblem(note));
    if (this.noteError()) return this.focusNote();
    const request: ShareRequest = {
      kind: this.kind,
      id: this.event()!.id,
      contacts: chosen.flatMap((x) => x.id ?? []),
      people: chosen.filter((x) => !x.id).map(({ name, email }) => ({ name, email })),
      note: note || null,
    };
    const body = JSON.stringify(request);
    if (this.last?.body !== body) this.last = { body, key: crypto.randomUUID() };
    this.sending.set(true);
    try {
      await this.client.send(request, this.last.key);
      this.last = undefined;
      this.sent.set(this.names());
      this.focusHeading();
    } catch (error) {
      await this.explain(error);
    } finally {
      this.sending.set(false);
    }
  }

  protected again() {
    this.list.clear();
    this.sent.set('');
    this.focusHeading();
  }

  protected async undo() {
    const { name, undo } = this.removed()!;
    this.removed.set(undefined);
    await undo().catch(() =>
      this.problem.set({ title: `Couldn’t put ${name} back.`, text: 'Add them again below.' }),
    );
  }

  private async explain(error: unknown) {
    if (this.over(error)) return this.focusHeading();
    const answer = error instanceof HttpErrorResponse ? error : undefined;
    const kept = 'Your choices and your note are still here.';
    const fields = answer?.status === 400 ? answer.error?.errors : undefined;
    if (fields?.note) {
      this.noteError.set(fields.note[0]);
      return this.focusNote();
    }
    switch (answer?.status) {
      case 401:
        return void this.router.navigate(['/sign-in'], {
          queryParams: { return: this.router.url },
        });
      case 409:
        this.list.stop(answer.error?.stopped ?? []);
        return this.problem.set({
          title: `${answer.error?.detail}.`,
          text: 'They’re no longer picked. Nothing has been sent.',
        });
      case 429:
        return this.problem.set({
          title: 'You’ve shared a lot today.',
          text: 'Try again tomorrow.',
        });
      case 404:
        // Someone picked here was removed or changed somewhere else.
        await this.list.load().catch(() => undefined);
    }
    this.problem.set({
      title: fields?.people?.[0] ?? 'Couldn’t share this. Please try again.',
      text: kept,
    });
  }

  private over(error: unknown) {
    if (!(error instanceof HttpErrorResponse && error.status === 410)) return false;
    this.gone.set(error.error?.detail || 'This event is no longer listed.');
    return true;
  }

  private focusNote() {
    afterNextRender(() => this.noteBox()?.focus(), { injector: this.injector });
  }

  private focusHeading() {
    afterNextRender(() => this.heading()?.nativeElement.focus(), { injector: this.injector });
  }
}
