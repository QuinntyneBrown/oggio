import { Component, computed, input, linkedSignal } from '@angular/core';
import type { FilmRelease } from '@oggio/api';
import { Destination } from '../destination';
import { filmOpening, filmRuntime } from '../film-summary/film-format';
import { Landscape } from '../landscape/landscape';

/**
 * A film in a carousel (L2-414 criterion 8). The whole card is one link to the film's page, which
 * is told the carousel so it can find a film Today does not list. It has no Share and no Not interested.
 */
@Component({
  selector: 'og-carousel-film',
  imports: [Destination, Landscape],
  styleUrl: './carousel-source.scss',
  template: `
    @let item = film();
    <a class="card" [ogDestination]="page()">
      <span class="sr-only">{{ name() }}</span>
      <span class="visual" aria-hidden="true">
        <span class="art">
          @if (poster(); as path) {
            <img [src]="path" alt="" loading="lazy" decoding="async" (error)="poster.set('')" />
          } @else {
            <og-landscape />
          }
          <span class="label">Film</span>
        </span>
        <span class="meta">{{ opening() ? 'Opens ' + opening() : 'In theatres' }}</span>
        <span class="title">{{ item.title }}</span>
        <span class="where">{{ facts().join(' · ') }}</span>
      </span>
    </a>
  `,
})
export class CarouselFilm {
  readonly film = input.required<FilmRelease>();
  /** The household's date. A film that opens after it reads "Opens {day}". */
  readonly today = input.required<string>();
  /** The carousel it sits in, passed on to the film's page. */
  readonly carousel = input('');
  protected readonly poster = linkedSignal(() => this.film().poster);
  protected readonly page = computed(() => {
    const carousel = this.carousel();
    return (
      '/today/films/' +
      this.film().id +
      (carousel ? '?carousel=' + encodeURIComponent(carousel) : '')
    );
  });
  /** The short opening day, or '' once the film is in theatres. */
  protected readonly opening = computed(() =>
    this.film().release.slice(0, 10) > this.today().slice(0, 10)
      ? filmOpening(this.film().release)
      : '',
  );
  protected readonly facts = computed(() =>
    [this.film().certificate || 'Not yet rated', filmRuntime(this.film().runtime)].filter(Boolean),
  );
  protected readonly name = computed(() =>
    [
      this.film().title,
      'film',
      this.opening() ? 'opens ' + this.opening() : 'in theatres',
      ...this.facts(),
    ].join(', '),
  );
}
