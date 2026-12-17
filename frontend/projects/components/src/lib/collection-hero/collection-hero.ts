import { Component, computed, input } from '@angular/core';
import { eventCount, type CollectionHeroImage } from '../collection-page/collection';
import { IllustrationLabel } from '../illustration-label/illustration-label';
import { PageHeading } from '../page-heading/page-heading';

/**
 * A collection's picture from edge to edge, with its count, name and tagline on a dark band across the
 * bottom (L2-332 criterion 3). The band keeps the text readable on any picture (L2-343 criterion 5).
 */
@Component({
  selector: 'og-collection-hero',
  imports: [IllustrationLabel, PageHeading],
  host: { class: 'og-ui' },
  styleUrl: './collection-hero.scss',
  template: `
    @if (image() !== undefined) {
      @if (image(); as picture) {
        <img
          [src]="picture.src"
          [srcset]="picture.srcset"
          sizes="(min-width: 62rem) 100vw, (min-width: 36rem) 132vw, 175vw"
          [alt]="picture.alt"
          [class]="picture.focus"
          fetchpriority="high"
        />
        @if (picture.illustration) {
          <div class="label"><og-illustration-label /></div>
        }
      } @else {
        <div class="waiting" aria-hidden="true"></div>
      }
      <div class="band">
        <p class="count">{{ line() }}</p>
        <h1 ogPageHeading>{{ name() }}</h1>
        <p class="tagline">{{ tagline() }}</p>
      </div>
    } @else {
      <div class="waiting" aria-hidden="true"></div>
    }
  `,
})
export class CollectionHero {
  /** Leave it out while the collection loads. A placeholder keeps the place of one that is loading or null. */
  readonly image = input<CollectionHeroImage | null>();
  readonly name = input('');
  readonly tagline = input('');
  readonly count = input(0);
  protected readonly line = computed(() => 'Collection · ' + eventCount(this.count()));
}
