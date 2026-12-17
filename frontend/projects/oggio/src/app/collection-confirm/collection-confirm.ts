import { Component, computed, effect, ElementRef, inject, signal, viewChild } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { CollectionClient, collectionCadence, type ConfirmState } from '@oggio/api';
import { Alert, Button, Link, Spinner, WelcomeScreen } from '@oggio/components';

/** L2-335 criteria 10 to 12: the page a confirmation email links to. It changes nothing until asked. */
@Component({
  selector: 'og-collection-confirm',
  imports: [Alert, Button, Link, Spinner, WelcomeScreen],
  host: { class: 'og-ui' },
  styles: '.notice { margin-bottom: var(--space-5); }',
  templateUrl: './collection-confirm.html',
})
export class CollectionConfirm {
  private readonly client = inject(CollectionClient);
  private readonly route = inject(ActivatedRoute).snapshot;
  private readonly slug = this.route.paramMap.get('slug') ?? '';
  private readonly link = this.route.queryParamMap.get('t') ?? '';
  private readonly screen = viewChild<unknown, ElementRef<HTMLElement>>(WelcomeScreen, {
    read: ElementRef,
  });

  private readonly answer = signal<ConfirmState | undefined>(undefined);
  /** Waiting is also what shows when the link could not be read, so "Confirm" can still be tried. */
  protected readonly state = signal<'loading' | ConfirmState['state']>('loading');
  protected readonly busy = signal(false);
  protected readonly failed = signal(false);
  private readonly pressed = signal(false);
  private readonly name = computed(() => this.answer()?.name ?? '');
  protected readonly page = computed(() => '/c/' + (this.answer()?.slug ?? this.slug));

  protected readonly heading = computed(() => {
    switch (this.state()) {
      case 'loading':
        return 'Checking your link…';
      case 'waiting':
        return this.name() ? `Confirm your ${this.name()} updates` : 'Confirm your updates';
      case 'confirmed':
        return 'You’re in';
      case 'expired':
        return 'This link has expired';
    }
  });
  protected readonly lead = computed(() => {
    switch (this.state()) {
      case 'loading':
        return '';
      case 'waiting':
        return 'Not you? Close this page and nothing changes.';
      case 'confirmed':
        return `We’ll email you ${collectionCadence(this.answer()?.cadence).inside} with what’s new in ${this.name()}.`;
      case 'expired':
        return this.name() ? 'Sign up again on the' : '';
    }
  });
  protected readonly again = computed(() =>
    this.state() === 'expired' && this.name()
      ? { words: this.name() + ' page', href: this.page() }
      : undefined,
  );

  constructor() {
    this.client.confirmDetails(this.slug, this.link).then(
      (answer) => this.show(answer),
      () => {
        this.failed.set(true);
        this.state.set('waiting');
      },
    );
    // The button goes away, so the outcome takes the focus.
    effect(() => {
      if (!this.pressed() || this.state() === 'waiting') return;
      queueMicrotask(() => this.screen()?.nativeElement.querySelector<HTMLElement>('h1')?.focus());
    });
  }
  private show(answer: ConfirmState) {
    this.answer.set(answer);
    this.state.set(answer.state);
  }

  protected async confirm() {
    if (this.busy()) return;
    this.busy.set(true);
    this.failed.set(false);
    try {
      const answer = await this.client.confirm(this.slug, this.link);
      this.pressed.set(true);
      this.show(answer);
    } catch {
      this.failed.set(true);
    } finally {
      this.busy.set(false);
    }
  }
}
