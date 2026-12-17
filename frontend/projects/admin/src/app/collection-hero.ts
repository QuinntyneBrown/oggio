import { Component, computed, input, model, viewChild } from '@angular/core';
import { Alert, FormField, Icon, TextField } from '@oggio/components';
import { photoSrc, type HeroChoice, type HeroImage } from './collections-api';
import { HeroSheet } from './hero-sheet';

/** The hero in the editor: its picture at the widest crop, the edge to keep and its words (L2-327). */
@Component({
  selector: 'og-collection-hero',
  imports: [Alert, FormField, HeroSheet, Icon, TextField],
  styleUrl: './collection-hero.scss',
  template: `
    <section aria-labelledby="hero-title">
      <div class="top">
        <h2 id="hero-title">Hero image</h2>
        <button class="replace" type="button" data-field="hero" (click)="sheet().start()">
          <og-icon name="images" />{{ hero() ? 'Replace' : 'Choose'
          }}<span class="sr-only">{{ hero() ? ' the hero image' : ' a hero image' }}</span>
        </button>
      </div>
      @if (problem()) {
        <og-alert tone="danger">{{ problem() }}</og-alert>
      }
      @if (hero(); as image) {
        <div class="frame">
          <img [src]="src()" [alt]="image.alt" [style.object-position]="edge()" />
        </div>
        <div class="keep" role="group" aria-labelledby="keep-title">
          <span id="keep-title">Keep in view</span>
          @for (option of edges; track option.focus) {
            <button
              type="button"
              [attr.aria-pressed]="image.focus === option.focus"
              (click)="change({ focus: option.focus })"
            >
              {{ option.label }}
            </button>
          }
        </div>
        <og-form-field
          data-field="alt"
          label="Alt text"
          [help]="image.alt.trim() ? 'Read aloud by screen readers' : 'Required before publishing'"
          [counter]="image.alt.length + ' / 140'"
          [error]="altProblem()"
        >
          <og-text-field
            [value]="image.alt"
            (valueChange)="change({ alt: $event })"
            [maxLength]="140"
            autocomplete="off"
          />
        </og-form-field>
      } @else {
        <p class="frame none"><og-icon name="image-off" />No hero image yet</p>
      }
    </section>
    <og-hero-sheet [current]="hero()" [name]="name()" (chosen)="use($event)" />
  `,
})
export class CollectionHero {
  readonly hero = model.required<HeroImage | null>();
  /** The collection's name, which drafts the prompt of a generated hero (L2-365). */
  readonly name = input('');
  readonly problem = input('');
  readonly altProblem = input('');
  protected readonly sheet = viewChild.required(HeroSheet);
  protected readonly edges = [
    { focus: 'top', label: 'Top' },
    { focus: 'middle', label: 'Middle' },
    { focus: 'bottom', label: 'Bottom' },
  ] as const;
  protected readonly src = computed(() => photoSrc(this.hero()?.photoId ?? ''));
  protected readonly edge = computed(
    () => ({ top: '50% 0%', middle: '50% 50%', bottom: '50% 100%' })[this.hero()!.focus],
  );

  protected change(part: Partial<HeroImage>) {
    this.hero.update((hero) => hero && { ...hero, ...part });
  }
  /** A new picture starts from the middle, with its own words. */
  protected use(choice: HeroChoice) {
    this.hero.set({ photoId: choice.photoId, alt: choice.alt, focus: 'middle' });
  }
}
