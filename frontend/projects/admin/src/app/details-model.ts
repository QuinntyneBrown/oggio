/** The ways of travelling an event can carry a note for (L2-304). */
export const ways = ['car', 'transit', 'bike', 'walk'] as const;
export type Way = (typeof ways)[number];

/** The optional details of one event, as the API stores them. An absent key has nothing stored. */
export interface EventDetails {
  summary?: string;
  about?: string[];
  goodToKnow?: string[];
  ages?: string;
  priceNote?: string;
  address?: string;
  organiser?: string;
  gettingThere?: Partial<Record<Way, string>>;
  status?: 'sold-out' | 'cancelled';
}

export interface DetailsPage {
  title: string;
  when: string;
  venue: string;
  /** The event's public address, such as `/e/seashore-safari-1a2b`. The home page's original pick has none. */
  address: string | null;
  /** A save names the version it was read at (L2-303). */
  version: string;
  changedBy: string | null;
  changedAt: string | null;
  details: EventDetails;
}

interface TextField {
  label: string;
  /** Characters allowed, for each paragraph or line of a list. */
  limit: number;
  hint: string;
  /** A list, one entry on each line: how many it may hold and what one is called. */
  list?: { most: number; one: string; many: string };
  rows?: number;
}

const way = (label: string): TextField => ({
  label,
  limit: 120,
  hint: 'Shows under “Getting there”.',
});

/** Every text field, in the order of the page. The limits are those of L2-304. */
export const textFields = {
  summary: {
    label: 'Summary',
    limit: 200,
    rows: 3,
    hint: 'Shows under the title on the event page, and as the description when the link is shared.',
  },
  about: {
    label: 'About',
    limit: 600,
    rows: 7,
    list: { most: 4, one: 'paragraph', many: 'paragraphs' },
    hint: 'Shows under “About”. Up to 4 paragraphs, one on each line. The count is for the longest.',
  },
  goodToKnow: {
    label: 'Good to know',
    limit: 80,
    rows: 5,
    list: { most: 8, one: 'line', many: 'lines' },
    hint: 'Shows as a list under “Good to know”. Up to 8 lines. The count is for the longest.',
  },
  ages: {
    label: 'Ages',
    limit: 40,
    hint: 'Shows with When and Where, in place of the age range from the listing.',
  },
  priceNote: { label: 'Price note', limit: 120, hint: 'Shows under the price.' },
  address: { label: 'Address', limit: 120, hint: 'Shows under the venue.' },
  organiser: {
    label: 'Organiser',
    limit: 80,
    hint: 'Shows in the “Organiser” panel and at the foot of the page.',
  },
  car: way('By car'),
  transit: way('By transit'),
  bike: way('By bike'),
  walk: way('On foot'),
} satisfies Record<string, TextField>;

export type TextKey = keyof typeof textFields;
export const textKeys = Object.keys(textFields) as TextKey[];
const field = (key: TextKey): TextField => textFields[key];

export const statuses = [
  { value: '', label: 'Running as listed' },
  { value: 'sold-out', label: 'Sold out' },
  { value: 'cancelled', label: 'Cancelled' },
];

/** What the form holds: every field as text, with a list on separate lines. */
export type DetailValues = Record<TextKey | 'status', string>;

export function detailValues(details: EventDetails): DetailValues {
  const there = details.gettingThere ?? {};
  return {
    summary: details.summary ?? '',
    about: (details.about ?? []).join('\n'),
    goodToKnow: (details.goodToKnow ?? []).join('\n'),
    ages: details.ages ?? '',
    priceNote: details.priceNote ?? '',
    address: details.address ?? '',
    organiser: details.organiser ?? '',
    car: there.car ?? '',
    transit: there.transit ?? '',
    bike: there.bike ?? '',
    walk: there.walk ?? '',
    status: details.status ?? '',
  };
}

/** The entries of a field as the server keeps them: trimmed, with empty ones left out. */
function entries(key: TextKey, value: string) {
  return (field(key).list ? value.split('\n') : [value])
    .map((entry) => entry.trim())
    .filter(Boolean);
}

/** What a save sends. Every known key is named, and `null` removes one that is now empty. */
export function detailsToSave(values: DetailValues) {
  const text = (key: TextKey) => values[key].trim() || null;
  const list = (key: TextKey) => {
    const lines = entries(key, values[key]);
    return lines.length ? lines : null;
  };
  const there = ways.flatMap((name) => (text(name) ? [[name, text(name)]] : []));
  return {
    summary: text('summary'),
    about: list('about'),
    goodToKnow: list('goodToKnow'),
    ages: text('ages'),
    priceNote: text('priceNote'),
    address: text('address'),
    organiser: text('organiser'),
    gettingThere: there.length ? (Object.fromEntries(there) as Record<Way, string>) : null,
    status: values.status || null,
  };
}

const characters = (count: number) => (count === 1 ? '1 character' : count + ' characters');

/** Characters over the limit for the longest entry. Negative while there is room. */
function over(key: TextKey, value: string) {
  return Math.max(0, ...entries(key, value).map((entry) => entry.length)) - field(key).limit;
}

/** "94 characters left", or "29 characters over". A list counts its longest entry. */
export function remaining(key: TextKey, value: string) {
  const extra = over(key, value);
  return extra > 0 ? characters(extra) + ' over' : characters(-extra) + ' left';
}

export interface Problem {
  key: TextKey;
  /** The line under the field. */
  message: string;
  /** The same problem, as a link in the summary. */
  short: string;
}

// The server refuses the same two forms (L2-304).
const webAddress = /:\/\/|www\./i;

/** The first thing wrong with each field, in the order of the page. */
export function detailProblems(values: DetailValues): Problem[] {
  return textKeys.flatMap((key): Problem[] => {
    const { label, list } = field(key);
    const found = entries(key, values[key]);
    const extra = over(key, values[key]);
    if (list && found.length > list.most)
      return [
        {
          key,
          message: `${label} can have up to ${list.most} ${list.many}.`,
          short: `${label} has too many ${list.many}`,
        },
      ];
    if (extra > 0)
      return [
        {
          key,
          message: `${list ? `A ${list.one} of ${label}` : label} is ${characters(extra)} too long.`,
          short: `${label} is too long`,
        },
      ];
    if (found.some((entry) => webAddress.test(entry)))
      return [
        {
          key,
          message: `${label} can’t hold a web address.`,
          short: `${label} can’t hold a web address`,
        },
      ];
    return [];
  });
}

/** Where each key of a refused save is shown. Getting there comes back as one key for its four notes. */
const serverKeys: Record<string, { key: TextKey; label: string }> = {
  ...Object.fromEntries(textKeys.map((key) => [key, { key, label: field(key).label }])),
  gettingThere: { key: 'car', label: 'Getting there' },
};

/**
 * The fields a 400 names, or nothing when it names none this page can show, such as a key from
 * a newer release.
 */
export function refusedProblems(body: unknown): Problem[] {
  const errors = (body as { errors?: Record<string, unknown> } | null)?.errors;
  if (!errors || typeof errors !== 'object') return [];
  const found = Object.entries(errors).flatMap(([name, messages]): Problem[] => {
    const shown = serverKeys[name];
    const message = Array.isArray(messages) ? messages[0] : messages;
    if (!shown || typeof message !== 'string' || !message) return [];
    return [{ key: shown.key, message, short: `${shown.label}: ${message.replace(/\.$/, '')}` }];
  });
  return found.sort((a, b) => textKeys.indexOf(a.key) - textKeys.indexOf(b.key));
}

const day = new Intl.DateTimeFormat('en-GB', {
  timeZone: 'America/Toronto',
  day: 'numeric',
  month: 'long',
});

/** "12 June", in the clock the catalogue's events use. */
export function changedOn(at: string) {
  return day.format(new Date(at));
}
