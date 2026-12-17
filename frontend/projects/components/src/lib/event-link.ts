/** How much of an event's ID its address carries. */
const shortId = 16;

/**
 * The event's page, `/e/{slug}`, built as the server builds it (L2-293). Only the ID finds the
 * event, and the page corrects the words, so a card needs no more than it already shows. A card
 * with no event ID, such as a sample or an imported file, has no page.
 */
export function eventLink(title: string, venue: string, id: string | null | undefined) {
  if (!id) return null;
  const words = `${title} ${venue}`
    .normalize('NFD')
    .replace(/\p{Mn}/gu, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-/, '')
    .slice(0, 80)
    .replace(/-+$/, '');
  const short = id.slice(0, shortId).toLowerCase();
  return '/e/' + (words ? words + '-' + short : short);
}
