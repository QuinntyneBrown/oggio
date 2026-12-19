import type { CarouselEvent, CarouselRestaurant, FilmRelease } from '@oggio/api';

/** One card of a carousel, in the order it is drawn. */
export type CarouselItem =
  | { kind: 'event'; event: CarouselEvent }
  | { kind: 'film'; film: FilmRelease }
  | { kind: 'restaurant'; restaurant: CarouselRestaurant };

/** A key that tells cards of every kind apart, for `@for` tracking. */
export function carouselKey(item: CarouselItem) {
  return item.kind === 'event'
    ? 'event:' + item.event.id
    : item.kind === 'film'
      ? 'film:' + item.film.id
      : 'restaurant:' + item.restaurant.slug;
}

/**
 * One of each in turn: an event, then a film, then a restaurant. A kind that has run out is passed
 * over (L2-414 criterion 4). The server sends each list in its own order and no combined one.
 */
export function inTurn(
  events: readonly CarouselEvent[],
  films: readonly FilmRelease[] = [],
  restaurants: readonly CarouselRestaurant[] = [],
): CarouselItem[] {
  const items: CarouselItem[] = [];
  for (let i = 0; i < Math.max(events.length, films.length, restaurants.length); i++) {
    if (i < events.length) items.push({ kind: 'event', event: events[i] });
    if (i < films.length) items.push({ kind: 'film', film: films[i] });
    if (i < restaurants.length) items.push({ kind: 'restaurant', restaurant: restaurants[i] });
  }
  return items;
}
