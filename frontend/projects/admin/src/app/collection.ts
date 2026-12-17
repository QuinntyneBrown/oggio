import { HttpErrorResponse } from '@angular/common/http';
import {
  afterNextRender,
  afterRenderEffect,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  resource,
  signal,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  Alert,
  Button,
  Dialog,
  FormField,
  Icon,
  Link,
  PageHeading,
  Textarea,
  TextField,
} from '@oggio/components';
import { Action, AdminApi } from './admin-api';
import { described, detailProblems, editedWhen, slugTyped } from './collection-words';
import { CollectionHero } from './collection-hero';
import { CollectionsApi, type CollectionWords, type HeroImage } from './collections-api';
import { CopyLink } from './copy-link';
import { Feedback } from './feedback';
import { LoadState } from './load-state';

/** The editor of one collection: its details and hero, its draft and its history (L2-326, L2-327, L2-330, L2-341). */
@Component({
  selector: 'og-collection',
  imports: [
    Alert,
    Button,
    CollectionHero,
    CopyLink,
    Dialog,
    Feedback,
    FormField,
    Icon,
    Link,
    LoadState,
    PageHeading,
    RouterLink,
    Textarea,
    TextField,
  ],
  templateUrl: './collection.html',
  styleUrl: './collection.scss',
  host: { '(window:beforeunload)': 'beforeUnload($event)' },
})
export class Collection {
  private readonly api = inject(CollectionsApi);
  private readonly session = inject(AdminApi).session;
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly injector = inject(Injector);
  private readonly messages = viewChild.required(Feedback);
  readonly id = input.required<string>();
  protected readonly source = resource({
    params: () => this.id(),
    loader: ({ params }) => this.api.get(params),
  });
  private readonly detail = computed(() =>
    this.source.hasValue() ? this.source.value() : undefined,
  );
  protected readonly item = computed(() => {
    const detail = this.detail();
    return detail ? described(detail.row) : null;
  });
  protected readonly history = computed(() =>
    (this.detail()?.history ?? []).map((line) => ({ ...line, when: editedWhen(line.at) })),
  );
  protected readonly gone = computed(() => {
    const error = this.source.error();
    return ((error?.cause ?? error) as HttpErrorResponse | undefined)?.status === 404;
  });
  protected readonly slugTyped = slugTyped;
  protected readonly values = linkedSignal<CollectionWords | undefined>(() => this.detail()?.draft);
  protected readonly dirty = computed(
    () => JSON.stringify(this.values()) !== JSON.stringify(this.detail()?.draft),
  );
  protected readonly problems = linkedSignal<unknown, ReturnType<typeof detailProblems>>({
    source: this.detail,
    computation: () => ({}),
  });
  /** Who saved first, once a save was refused for it. */
  protected readonly stale = linkedSignal({ source: this.detail, computation: () => '' });
  protected readonly task = new Action();
  protected readonly confirmLeave = signal<((answer: boolean) => void) | null>(null);

  constructor() {
    // The bar arrives with the first change. Keep the field being typed in clear of it on a small phone.
    afterRenderEffect(() => {
      if (this.dirty() && this.host.contains(document.activeElement))
        document.activeElement!.scrollIntoView({ block: 'nearest' });
    });
  }

  protected type(field: Exclude<keyof CollectionWords, 'hero'>, words: string) {
    this.values.update((values) => values && { ...values, [field]: words });
    this.problems.update((all) => ({ ...all, [field]: undefined }));
  }
  protected setHero(hero: HeroImage | null) {
    this.values.update((values) => values && { ...values, hero });
    this.problems.update((all) => ({
      ...all,
      hero: undefined,
      alt: undefined,
      focus: undefined,
    }));
  }
  protected save() {
    const typed = this.values();
    const version = this.detail()?.version;
    if (!typed || !version) return;
    this.problems.set(detailProblems(typed));
    if (Object.keys(this.problems()).length) return this.focusProblem();
    return this.task.run(async () => {
      try {
        const saved = await this.api.save(this.id(), {
          version,
          name: typed.name.trim(),
          tagline: typed.tagline.trim(),
          intro: typed.intro.trim(),
          slug: typed.slug,
          hero: typed.hero && { ...typed.hero, alt: typed.hero.alt.trim() },
        });
        // Anything typed while the save travelled stays, as a new change.
        const now = this.values();
        this.source.set(saved);
        if (now !== typed) this.values.set(now);
        else this.focusHeading();
        this.messages().show('Draft saved');
      } catch (error) {
        this.refused(error);
      }
    });
  }
  private refused(error: unknown) {
    const problem = error instanceof HttpErrorResponse ? error.error : null;
    if (problem?.field) {
      this.problems.set({ [problem.field]: problem.detail });
      this.focusProblem();
    } else if (problem?.actor) {
      this.stale.set(`${problem.actor} changed this collection ${editedWhen(problem.at)}.`);
    } else {
      this.messages().error('Couldn’t save. Try again.', 'Try again', () => void this.save());
    }
  }
  private focusProblem() {
    afterNextRender(() => this.host.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus(), {
      injector: this.injector,
    });
  }
  /** The bar goes once nothing is unsaved, so focus waits on the heading. */
  private focusHeading() {
    this.host.querySelector('h1')?.focus();
  }
  protected discard() {
    this.values.set(this.detail()?.draft);
    this.problems.set({});
    this.focusHeading();
  }
  protected reload() {
    this.focusHeading();
    this.source.reload();
  }
  canLeave(): boolean | Promise<boolean> {
    if (!this.dirty()) return true;
    if (this.task.busy() || this.confirmLeave()) return false;
    return new Promise((resolve) => this.confirmLeave.set(resolve));
  }
  protected decide(leave: boolean) {
    this.confirmLeave()?.(leave);
    this.confirmLeave.set(null);
  }
  protected beforeUnload(event: BeforeUnloadEvent) {
    if (this.session()?.me && this.dirty()) event.preventDefault();
  }
}
