import {
  collectionAddress,
  type CollectionCard,
  type CollectionDraftView,
  type CollectionView,
} from './collection';
import { eventDay, eventDayLong, eventDayShort, eventPrice, eventTime } from './event-page';

/** "All ages", "Ages 6+" or "Ages 4–10". */
function ages(range: CollectionCard['ages']) {
  if (!range || (range.min <= 0 && range.max >= 99)) return 'All ages';
  return `Ages ${range.min}${range.max >= 99 ? '+' : '–' + range.max}`;
}

function card(event: CollectionCard, site: string) {
  const time = eventTime(event.start);
  const facts = [event.venue, eventPrice(event.price, false), ages(event.ages)];
  return {
    id: event.id,
    href: site + '/e/' + event.slug,
    title: event.title,
    when: `${eventDayShort(event.start)} · ${time}`,
    venue: event.venue,
    where: facts.join(' · '),
    name: [event.title, eventDayLong(event.start), time, ...facts].join(', '),
    photo: event.photo?.src,
    listing: /^https?:\/\//i.test(event.url ?? '') ? event.url : undefined,
  };
}

type Card = ReturnType<typeof card>;
type Section =
  | { kind: 'carousel'; title: string; events: Card[] }
  | { kind: 'text'; heading: string; paragraphs: string[] }
  | { kind: 'featured'; event: Card; why: string };

/** A kind this version does not know is left out, so the page can gain sections before every tab reloads. */
function section(item: CollectionView['sections'][number], site: string): Section[] {
  switch (item.kind) {
    case 'carousel':
      return [{ ...item, events: item.events.map((event) => card(event, site)) }];
    case 'featured':
      return [{ ...item, event: card(item.event, site) }];
    case 'text':
      return [item];
    default:
      return [];
  }
}

/** A collection in the words its page shows. `site` goes before each link, for a page on another host. */
export function collectionContent(view: CollectionView | CollectionDraftView, site = '') {
  const { hero } = view;
  return {
    name: view.name,
    tagline: view.tagline,
    intro: view.intro,
    count: view.count,
    address: collectionAddress(view.slug).replace('https://', ''),
    updated: eventDay(view.updatedOn).split(' ').slice(1).join(' '),
    hero: hero
      ? {
          src: hero.images.at(-1)?.src ?? '',
          srcset: hero.images.map(({ src, width }) => `${src} ${width}w`).join(', '),
          alt: hero.alt,
          focus: hero.focus,
        }
      : null,
    sections: view.sections.flatMap((item) => section(item, site)),
  };
}
