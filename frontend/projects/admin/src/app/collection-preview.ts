import { Component, computed, inject, input } from '@angular/core';
import { CollectionQueries } from './collection-queries';
import { sectionTitle, type EditedSection } from './collection-words';
import {
  photoSrc,
  type CollectionChoice,
  type CollectionEvent,
  type CollectionRestaurant,
  type CollectionWords,
  type RuleMatch,
} from './collections-api';

const mostThumbs = 5;

/** The page in miniature beside the editor, as typed and before it is saved (L2-329 criterion 11). */
@Component({
  selector: 'og-collection-preview',
  styleUrl: './collection-preview.scss',
  template: `
    <section aria-labelledby="preview-title">
      <h2 id="preview-title">Page preview</h2>
      <div class="page">
        <p class="address">oggio.ca/c/{{ draft().slug }}</p>
        <div class="hero">
          @if (draft().hero; as hero) {
            <img [src]="photoSrc(hero.photoId)" alt="" [attr.data-focus]="hero.focus" />
          }
          <div class="band">
            <strong>{{ draft().name.trim() || 'Untitled' }}</strong>
            @if (draft().tagline.trim(); as tagline) {
              <span>{{ tagline }}</span>
            }
          </div>
        </div>
        <ul>
          @for (block of blocks(); track $index) {
            <li [class]="block.kind">
              @switch (block.kind) {
                @case ('carousel') {
                  <p>
                    <strong>{{ block.title }}</strong>
                    @if (block.events !== null) {
                      · {{ block.events }}
                    }
                  </p>
                  @if (block.events) {
                    <span class="thumbs">
                      @for (photo of block.photos; track $index) {
                        <img [src]="photo" alt="" />
                      }
                    </span>
                  } @else if (block.events === 0) {
                    <small>No events</small>
                  }
                }
                @case ('featured') {
                  <img [src]="block.photos[0]" alt="" />
                  <strong>{{ block.title }}</strong>
                }
                @case ('text') {
                  <strong>{{ block.title }}</strong>
                  <small>{{ block.text }}</small>
                }
                @case ('signup') {
                  <strong>{{ block.title }}</strong>
                  <span class="field"></span>
                }
              }
            </li>
          }
        </ul>
        @if (restaurants().length) {
          <div class="eat">
            <p><strong>Places to eat</strong> · {{ eating().length }}</p>
            @for (place of eating(); track place.id) {
              <small>{{ place.name }}</small>
            }
            @if (hidden()) {
              <small>
                {{ hidden() }} not shown until {{ hidden() === 1 ? 'it is' : 'they are' }} published
              </small>
            }
          </div>
        }
      </div>
    </section>
  `,
})
export class CollectionPreview {
  private readonly queries = inject(CollectionQueries);
  readonly draft = input.required<CollectionWords & { sections: readonly EditedSection[] }>();
  readonly chosen = input.required<Pick<RuleMatch, 'count' | 'events'>>();
  readonly others = input.required<readonly CollectionChoice[]>();
  readonly emailsOff = input.required<boolean>();
  /** The collection's places to eat; only a published one shows on the page (L2-383). */
  readonly restaurants = input<readonly CollectionRestaurant[]>([]);
  protected readonly eating = computed(() =>
    this.restaurants().filter((place) => place.status === 'published'),
  );
  protected readonly hidden = computed(() => this.restaurants().length - this.eating().length);
  protected readonly photoSrc = photoSrc;
  /** The sections in order. One that families could not see is left out (L2-329 criterion 9). */
  protected readonly blocks = computed(() =>
    this.draft()
      .sections.filter(
        ({ kind, event }) =>
          (kind !== 'featured' || event) && (kind !== 'signup' || !this.emailsOff()),
      )
      .map((section) => {
        const { events, photos } = this.shown(section);
        return {
          kind: section.kind,
          title: sectionTitle(section),
          text: section.text,
          events: events === null ? null : Math.min(events, section.limit),
          photos: photos.slice(0, Math.min(mostThumbs, section.limit)),
        };
      }),
  );

  /** The events are null while nobody knows what a query finds. */
  private shown({ kind, event, source, query }: EditedSection): {
    events: number | null;
    photos: string[];
  } {
    const photos = (events: CollectionEvent[]) => events.map(({ photo }) => photo);
    if (kind === 'featured') return { events: 1, photos: photos([event!]) };
    const { count, events } = this.chosen();
    if (source === 'self') return { events: count, photos: photos(events) };
    if (source === 'query') {
      const answer = this.queries.of(query);
      if (!answer || answer.problem || answer.failed)
        return { events: query.trim() ? null : 0, photos: [] };
      return { events: answer.count, photos: photos(answer.events) };
    }
    return this.others().find(({ id }) => id === source) ?? { events: 0, photos: [] };
  }
}
