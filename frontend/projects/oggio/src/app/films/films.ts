import { Component, computed, inject } from '@angular/core';
import { OutingsClient, type FilmRelease } from '@oggio/api';
import {
  Button,
  Destination,
  FilmCredits,
  FilmSummary,
  Icon,
  PageHeading,
} from '@oggio/components';

/** L2-317: every film that opens in the next year, by month. */
@Component({
  imports: [Button, Destination, FilmCredits, FilmSummary, Icon, PageHeading],
  selector: 'og-films',
  styleUrl: './films.scss',
  templateUrl: './films.html',
})
export class Films {
  protected readonly films = inject(OutingsClient).comingFilms();
  protected readonly months = computed(() => {
    const months = new Map<string, FilmRelease[]>();
    if (!this.films.hasValue()) return [];
    for (const film of this.films.value()) {
      const key = film.release.slice(0, 7);
      months.set(key, [...(months.get(key) ?? []), film]);
    }
    return [...months].map(([key, films]) => ({
      key,
      films,
      name: new Intl.DateTimeFormat('en-GB', {
        month: 'long',
        year: 'numeric',
        timeZone: 'UTC',
      }).format(Date.parse(key + '-01')),
    }));
  });
  protected readonly reviewed = computed(
    () => this.films.hasValue() && !!this.films.value()[0]?.ratingSource,
  );

  protected jump(event: Event, month: string) {
    event.preventDefault();
    const heading = document.getElementById('month-' + month);
    heading?.focus({ preventScroll: true });
    heading?.scrollIntoView();
  }
}
