import { eventId, photo } from './event';

/** One event of "You may also like", as `GET /api/events/{id}/recommendations` sends it (L2-344). */
export function similar(n: number, event: object = {}, reason = 'More books & stories in Ottawa') {
  const id = n.toString(16).padStart(16, '0');
  return {
    event: {
      id,
      slug: `story-${n}-hall-${id}`,
      title: 'Story ' + n,
      start: '2026-07-19T10:00:00-04:00',
      venue: 'Hall',
      place: 'Ottawa',
      price: 0,
      ages: { min: 2, max: 6 },
      photo,
      ...event,
    },
    score: 60 - n,
    reason,
    signals: ['activity'],
  };
}
export type SimilarItem = ReturnType<typeof similar>;

export const suggestions = (items: SimilarItem[], id = eventId) => ({
  eventId: id,
  model: 'similar-events-v1',
  requestId: '0123456789abcdef',
  items,
});
export const row = (count: number) => Array.from({ length: count }, (_, i) => similar(i + 1));
