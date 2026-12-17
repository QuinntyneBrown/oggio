import { HttpErrorResponse } from '@angular/common/http';
import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  Injector,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { Button, Icon } from '@oggio/components';
import { Subject } from 'rxjs';
import { failure } from './admin-api';
import { ImportsApi, partBytes, type Reservation } from './imports-api';

type Phase = 'choose' | 'transfer' | 'checking' | 'ready' | 'lost' | 'cancelled';

@Component({
  selector: 'og-import-upload',
  imports: [Button, Icon],
  templateUrl: './import-upload.html',
  styleUrl: './import-upload.scss',
  host: {
    '(window:online)': 'online.set(true)',
    '(window:offline)': 'online.set(false)',
  },
})
export class ImportUpload {
  private readonly api = inject(ImportsApi);
  private readonly injector = inject(Injector);
  private readonly problem = viewChild<ElementRef<HTMLElement>>('problem');
  private readonly picker = viewChild<ElementRef<HTMLInputElement>>('picker');
  private readonly heading = viewChild<ElementRef<HTMLElement>>('heading');
  readonly destination = input.required<'drafts' | 'live'>();

  readonly phase = signal<Phase>('choose');
  protected readonly error = signal('');
  protected readonly online = signal(navigator.onLine);
  protected readonly over = signal(false);
  protected readonly file = signal<File | null>(null);
  /** Chosen files not yet sent, in the order they were chosen. */
  private queue: File[] = [];
  protected readonly results = signal<
    { id: string; live: boolean; name: string; rows: number | null; note: string | null }[]
  >([]);
  protected readonly sent = signal(0);
  protected readonly percent = computed(() => {
    const size = this.file()?.size;
    return size ? Math.floor((100 * this.sent()) / size) : 0;
  });
  /** One region says each phase. Progress is announced in quarters, never byte by byte. */
  protected readonly announcement = computed(() => {
    const quarter = Math.floor(this.percent() / 25) * 25;
    switch (this.phase()) {
      case 'transfer':
        return quarter ? `${quarter}% sent` : 'Uploading…';
      case 'checking':
        return 'Checking every row…';
      case 'cancelled':
        return 'Upload cancelled. Nothing was imported.';
      default:
        return '';
    }
  });

  private drags = 0;
  /** A reply for an earlier attempt is ignored. */
  private attempt = 0;
  private reservation?: Reservation;
  private runId = '';
  private readonly stop = new Subject<void>();

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      if (this.phase() === 'transfer' || this.phase() === 'checking') void this.discard();
    });
  }

  protected pick(event: Event) {
    event.preventDefault();
    this.picker()?.nativeElement.focus();
  }

  protected count(rows: number) {
    return rows === 1 ? '1 event' : `${rows.toLocaleString('en')} events`;
  }

  protected size(bytes: number) {
    return bytes < 1048576 ? `${Math.ceil(bytes / 1024)} KB` : `${(bytes / 1048576).toFixed(1)} MB`;
  }

  protected enter(event: DragEvent) {
    event.preventDefault();
    this.drags++;
    this.over.set(true);
  }
  protected leave() {
    if (--this.drags <= 0) this.over.set(false);
  }
  protected drop(event: DragEvent) {
    event.preventDefault();
    this.drags = 0;
    this.over.set(false);
    this.choose(event.dataTransfer?.files);
  }

  protected choose(files: FileList | null | undefined) {
    if (!files?.length || !this.online()) return;
    this.queue = Array.from(files);
    this.detailStatus.set('');
    this.results.set([]);
    this.next();
  }

  private next() {
    const file = this.queue.shift()!;
    this.file.set(file);
    this.reservation = {
      requestId: crypto.randomUUID(),
      fileName: file.name,
      length: file.size,
      destination: this.destination(),
    };
    this.runId = '';
    this.sent.set(0);
    void this.send();
  }

  /** Also the retry: the same reservation resolves the same attempt, and sending resumes. */
  protected async send() {
    const attempt = ++this.attempt;
    const stale = () => attempt !== this.attempt;
    const file = this.file()!;
    this.error.set('');
    this.show('transfer');
    try {
      let run = await this.api.reserve(this.reservation!);
      if (stale()) return;
      this.runId = run.id;
      while (run.status === 'Uploading' && run.received < file.size) {
        this.sent.set(run.received);
        run = await this.api.part(
          run.id,
          run.received,
          file.slice(run.received, run.received + partBytes),
          this.stop,
        );
        if (stale()) return;
      }
      this.sent.set(run.received);
      if (run.status === 'Uploading') {
        this.phase.set('checking');
        run = await this.api.check(run.id, this.stop);
        if (stale()) return;
      }
      this.results.update((done) => [
        ...done,
        {
          id: run.id,
          live: this.reservation!.destination === 'live',
          name: file.name,
          rows: run.rows,
          note: run.note,
        },
      ]);
      if (this.queue.length) return this.next();
      this.show('ready');
    } catch (error) {
      if (stale()) return;
      const lost =
        error instanceof HttpErrorResponse && (error.status === 0 || error.status >= 500);
      if (!lost) return this.refuse(failure(error));
      this.show('lost');
    }
  }

  protected readonly detailStatus = signal('');
  protected readonly applying = signal(false);
  protected async applyDetails(id: string) {
    if (this.applying()) return;
    this.applying.set(true);
    this.detailStatus.set('Checking event details…');
    try {
      const { added } = await this.api.applyDetails(id);
      this.detailStatus.set(
        added
          ? 'Added ' + added + ' fields to live events.'
          : 'No missing fields matched live events.',
      );
    } catch {
      this.detailStatus.set('Could not import details. Check the file and try again.');
    } finally {
      this.applying.set(false);
    }
  }

  protected async cancel() {
    void this.discard();
    this.reset();
    this.show('cancelled');
  }

  protected startOver() {
    this.reset();
    this.show('choose');
  }

  private reset() {
    this.attempt++;
    this.file.set(null);
    this.queue = [];
    this.reservation = undefined;
    this.runId = '';
    this.error.set('');
    this.phase.set('choose');
  }

  /** The server forgets the bytes. Losing this request costs nothing but their seven days. */
  private async discard() {
    const reservation = this.reservation;
    let id = this.runId;
    this.attempt++;
    this.stop.next();
    if (!reservation) return;
    try {
      // With no reply yet, the same reservation finds the attempt to cancel.
      id ||= (await this.api.reserve(reservation)).id;
      await this.api.cancel(id);
    } catch {
      // Offline. Nothing can be imported without a confirmation.
    }
  }

  private refuse(message: string) {
    this.attempt++;
    this.error.set(message);
    this.phase.set('choose');
    afterNextRender(() => this.problem()?.nativeElement.focus(), { injector: this.injector });
  }

  private show(phase: Phase) {
    this.phase.set(phase);
    afterNextRender(() => this.heading()?.nativeElement.focus(), { injector: this.injector });
  }
}
