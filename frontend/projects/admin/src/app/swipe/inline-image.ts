import {
  afterNextRender,
  Component,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
} from '@angular/core';
import { Button, Icon } from '@oggio/components';
import {
  InlineImages,
  type InlinePhase,
  type InlineSource,
  type InlineState,
} from './inline-images';

/**
 * "Generate image" for one item, right where the item shows: on a row of a list or on the Swipe card
 * (L2-410). One press makes one picture from a prompt nobody types. The picture is a preview until
 * "Save image" keeps it.
 */
@Component({
  selector: 'og-inline-image',
  imports: [Button, Icon],
  styleUrl: './inline-image.scss',
  // The swipe keys and a drag are not for this control (L2-409 criterion 4).
  host: { 'data-no-swipe-keys': '', '[class]': '"on-" + variant()' },
  template: `
    @let state = images.of(id());
    @let working = state.phase === 'generating';
    <span class="status" role="status" [class.sr-only]="working || !said(state)">{{
      said(state)
    }}</span>
    @if (state.phase === 'preview' || state.phase === 'saving') {
      <og-button class="save" size="sm" [loading]="state.phase === 'saving'" (activated)="save()"
        >Save image<span class="sr-only"> for {{ title() }}</span></og-button
      >
      <button
        type="button"
        class="drop"
        [disabled]="state.phase === 'saving'"
        (click)="images.drop(id())"
      >
        Discard<span class="sr-only"> the preview for {{ title() }}</span>
      </button>
    } @else {
      <!-- It keeps the focus while it works, so it is marked disabled and not made so. -->
      <button
        type="button"
        class="make"
        [attr.aria-disabled]="working || null"
        (click)="generate()"
      >
        <og-icon [name]="working ? 'loader' : 'sparkles'" />{{
          working ? 'Generating…' : has() ? 'Regenerate image' : 'Generate image'
        }}<span class="sr-only"> for {{ title() }}</span>
      </button>
    }
    @if (state.error) {
      <p class="problem" role="alert">{{ state.error }}</p>
    }
  `,
})
export class InlineImage {
  /** The item's ID, its title for the buttons' names, and whether it has a picture now. */
  readonly id = input.required<string>();
  readonly title = input.required<string>();
  readonly has = input.required<boolean>();
  /** What the generator is asked for. Nobody sees it here. */
  readonly prompt = input.required<string>();
  readonly source = input.required<InlineSource>();
  readonly variant = input<'row' | 'card'>('row');

  protected readonly images = inject(InlineImages);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly injector = inject(Injector);
  private before?: InlinePhase;

  constructor() {
    // The pressed button goes when the state changes, so focus moves to the one that takes its place.
    effect(() => {
      const phase = this.images.of(this.id()).phase;
      const before = this.before;
      this.before = phase;
      const next =
        before === 'generating' && phase === 'preview'
          ? '.save button'
          : (before === 'preview' || before === 'saving') && (phase === 'idle' || phase === 'saved')
            ? '.make'
            : '';
      const focused = document.activeElement;
      // Only when focus is here or nowhere: an admin who has moved on is not pulled back.
      if (!next || (focused && focused !== document.body && !this.host.contains(focused))) return;
      afterNextRender(() => this.host.querySelector<HTMLElement>(next)?.focus(), {
        injector: this.injector,
      });
    });
  }

  protected said(state: InlineState) {
    if (state.phase === 'generating') return 'Generating…';
    if (state.phase === 'saved') return 'Image saved';
    if (!state.preview) return '';
    return this.variant() === 'card' ? 'Not saved' : 'Preview. Not saved yet.';
  }
  protected generate() {
    const prompt = this.prompt();
    void this.images.generate(this.id(), () => this.source().make(prompt));
  }
  protected save() {
    const id = this.id();
    void this.images.save(id, (picture) => this.source().keep(id, picture));
  }
}
