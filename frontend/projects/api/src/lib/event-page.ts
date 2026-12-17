/** One event's public answer from `GET /api/events/{id}` (L2-293). A fact Oggio does not hold is absent. */
export interface EventFacts {
  /** The first 16 characters of the event's ID. */
  id: string;
  slug: string;
  title: string;
  /** In the event's own zone, with its offset. */
  start: string;
  end?: string;
  timeZone?: string;
  venue?: string;
  price?: number;
  /** The organiser's listing. */
  url?: string;
  category?: string;
  area?: string;
  provider?: string;
  position?: { latitude: number; longitude: number };
  ages?: { min: number; max: number };
  status?: 'past' | 'sold-out' | 'cancelled';
  checkedAt?: string;
  photos?: { src: string; alt: string; illustration?: boolean }[];
  score?: { number: number; sources: number };
  details?: EventDetails;
  otherDates?: { slug: string; start: string }[];
}

/** What staff added beside an event (L2-304). */
export interface EventDetails {
  summary?: string;
  about?: string[];
  goodToKnow?: string[];
  ages?: string;
  priceNote?: string;
  address?: string;
  organiser?: string;
  gettingThere?: { car?: string; transit?: string; bike?: string; walk?: string };
}

/** Events like one event, best first, from `GET /api/events/{id}/recommendations` (L2-344). */
export interface SimilarEvents {
  eventId: string;
  model: string;
  requestId: string;
  items: {
    event: {
      id: string;
      slug: string;
      title: string;
      start: string;
      venue: string;
      place?: string;
      price?: number;
      ages?: { min: number; max: number };
      photo?: string;
    };
    score: number;
    reason: string;
    signals: string[];
  }[];
}

/** Why an event fits this household, from `GET /api/events/{id}/fit` (L2-296). Never public. */
export interface EventFit {
  reason: string;
  minutes: number;
  mode: 'car' | 'walk';
}

/** The short ID at the end of an address, or null when it has none. */
export function eventIdOf(slug: string) {
  return /(?:^|-)([0-9a-f]{16})$/.exec(slug)?.[1] ?? null;
}

/** The event's one public address, as it is shared. */
export function eventAddress(slug: string) {
  return 'https://oggio.ca/e/' + slug;
}

const weekdays = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
const months = [
  'January',
  'February',
  'March',
  'April',
  'May',
  'June',
  'July',
  'August',
  'September',
  'October',
  'November',
  'December',
];

// The wall time is read as written. The browser's own zone plays no part.
function parts(instant: string) {
  const [year, month, day] = instant.slice(0, 10).split('-').map(Number);
  return {
    year,
    month,
    day,
    hour: Number(instant.slice(11, 13)),
    minute: instant.slice(14, 16),
    weekday: new Date(Date.UTC(year, month - 1, day)).getUTCDay(),
  };
}

/** "Sat 13 June". */
export function eventDay(instant: string) {
  const at = parts(instant);
  return `${weekdays[at.weekday]} ${at.day} ${months[at.month - 1]}`;
}

/** "Saturday 13 June", for a name read aloud. */
export function eventDayLong(instant: string) {
  const at = parts(instant);
  const weekday = ['Sun', 'Mon', 'Tues', 'Wednes', 'Thurs', 'Fri', 'Satur'][at.weekday] + 'day';
  return `${weekday} ${at.day} ${months[at.month - 1]}`;
}

/** "Sat 13 Jun", for a card. September is "Sept", as elsewhere in Canadian English. */
export function eventDayShort(instant: string) {
  const at = parts(instant);
  return `${weekdays[at.weekday]} ${at.day} ${at.month === 9 ? 'Sept' : months[at.month - 1].slice(0, 3)}`;
}

/** "11:00 AM". */
export function eventTime(instant: string) {
  const at = parts(instant);
  return `${at.hour % 12 || 12}:${at.minute} ${at.hour < 12 ? 'AM' : 'PM'}`;
}

/** "Sat 13 June · 11:00 AM – 11:45 AM", or "· end unlisted". */
export function eventWhen(start: string, end?: string) {
  return `${eventDay(start)} · ${eventTime(start)} ${end ? '– ' + eventTime(end) : '· end unlisted'}`;
}

/** `Free`, `From $6` or `Check price`. A card leaves out "From". */
export function eventPrice(price: number | null | undefined, from = true) {
  if (price === null || price === undefined) return 'Check price';
  if (!price) return 'Free';
  return (from ? 'From $' : '$') + (Number.isInteger(price) ? price : price.toFixed(2));
}
