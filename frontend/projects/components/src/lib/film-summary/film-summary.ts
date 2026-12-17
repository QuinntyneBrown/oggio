import { NgOptimizedImage } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import type { FilmRelease } from '@oggio/api';
import { Icon } from '../icon/icon';

@Component({
  selector: 'og-film-summary',
  host: { '[class.detail]': 'detail()' },
  imports: [Icon],
  styleUrl: './film-summary.scss',
  templateUrl: './film-summary.html',
})
export class FilmSummary {
  readonly film = input.required<FilmRelease>();
  /** The head of the film's own page: a larger poster, the projected title, the facts and the overview. */
  readonly detail = input(false);
  /** The film has not opened yet. */
  readonly coming = input(false);
  protected readonly opening = computed(() =>
    !this.coming() ? 'In theatres ·' : this.film().expected ? 'Expected' : 'Opens',
  );
  protected readonly rating = computed(() => this.film().certificate || 'Not yet rated');
  protected readonly facts = computed(() =>
    [this.rating(), this.duration()].filter(Boolean).join(' · '),
  );
  protected readonly date = computed(() =>
    new Intl.DateTimeFormat('en-GB', {
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    }).format(Date.parse(this.film().release)),
  );
  protected readonly duration = computed(() => {
    const minutes = this.film().runtime;
    return [
      Math.floor(minutes / 60) ? Math.floor(minutes / 60) + 'h' : '',
      minutes % 60 ? (minutes % 60) + 'm' : '',
    ]
      .join(' ')
      .trim();
  });
}

@Component({
  selector: 'og-film-credits',
  imports: [NgOptimizedImage],
  template: `<img ngSrc="/tmdb.svg" width="77" height="10" alt="TMDB" /> Film credits · This product
    uses the TMDB API but is not endorsed or certified by TMDB.`,
  styles: `
    :host {
      display: block;
      color: var(--color-fg-muted);
      font: var(--text-body-compact);
    }
    img {
      display: block;
      width: 77px;
      height: 10px;
      margin-block: var(--space-3);
    }
  `,
})
export class FilmCredits {}
