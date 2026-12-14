import { addDays } from '../search/intent';
import type { SearchEvent } from '../search/event-index';
import { fold } from '../search/topics';

export interface CalendarWindow {
  zone: string;
  first: string;
  days: 7 | 30;
  now: number;
}

export interface CalendarPage {
  provider: string;
  events: SearchEvent[];
  truncated?: boolean;
  next?: string;
  expiresAt?: number;
}

export function object(value: unknown): Record<string, unknown> {
  return value && typeof value === 'object' && !Array.isArray(value)
    ? (value as Record<string, unknown>)
    : {};
}

export function label(value: unknown, max = 240) {
  if (typeof value !== 'string' || value.length > max * 3) return null;
  const clean = value
    .replace(/&(?:amp|#38);/gi, '&')
    .replace(/&(?:#39|apos|rsquo);/gi, '’')
    .replace(/&quot;/gi, '"')
    .replace(/&nbsp;/gi, ' ')
    .replace(/[\u0000-\u001f\u007f\u202a-\u202e\u2066-\u2069]/g, ' ')
    .replace(/\s+/g, ' ')
    .trim();
  return clean && clean.length <= max && !/[<>]/.test(clean) ? clean : null;
}

export function publicLink(value: unknown) {
  if (typeof value !== 'string' || value.length > 2048 || !/^https:\/\//i.test(value)) return null;
  const url = URL.parse(value);
  if (
    !url ||
    url.username ||
    url.password ||
    url.port ||
    !/\.[a-z]{2,}\.?$/i.test(url.hostname) ||
    /\.(?:local|internal|localhost|test|invalid)\.?$/i.test(url.hostname)
  )
    return null;
  return url.href;
}

const blocked =
  /(?<![\p{L}\p{N}])(cancelled|canceled|sold[ -]?out|postponed|members only|online only|virtual only|test event|wait ?list only|join the wait ?list|private (event|function|rental)|registration (?:is |is now )?(?:closed|full)|(?:event|session) is full|annul[eé]e?s?|report[eé]e?s?|à guichets fermés|complet|complète)(?![\p{L}\p{N}])/iu;
// A provider's offline flag may also be set on webcasts and holiday closures.
const closure =
  /^closed(?:$| for\b| today\b| until\b)|\(\s*closed\s*\)|\b(?:venue|facility|library|centre|center) (?:is )?closed\b/i;
const remote =
  /^(?:virtual|online|en ligne)\s*[:–—-]|\(\s*(?:online|virtual|en ligne)\s*\)|\b(?:(?:virtual|online) (?:event|session|conference|workshop|class|seminar|concert|performance|screening)|webinar|zoom meeting|via zoom|on zoom|webinaire|sur zoom|en ligne (?:seulement|uniquement))\b/i;
const missingVenue =
  /^(?:online|virtual|zoom|webcast|livestream|en ligne|tba|tbd|to be (?:announced|determined))(?:\s*·|$)/i;
export function unavailable(value: unknown) {
  return (
    typeof value !== 'string' || blocked.test(value) || closure.test(value) || remote.test(value)
  );
}

function validDay(value: string) {
  return (
    /^\d{4}-\d{2}-\d{2}$/.test(value) &&
    Number.isFinite(Date.parse(value)) &&
    addDays(value, 0) === value
  );
}

const zones = new Map<string, Intl.DateTimeFormat>();
function partsAt(ms: number, zone: string) {
  if (!zones.has(zone)) {
    zones.set(
      zone,
      new Intl.DateTimeFormat('en-US', {
        timeZone: zone,
        year: 'numeric',
        month: '2-digit',
        day: '2-digit',
        hourCycle: 'h23',
        hour: '2-digit',
        minute: '2-digit',
        second: '2-digit',
        timeZoneName: 'longOffset',
      }),
    );
  }
  const parts = zones.get(zone)!.formatToParts(ms);
  const values = new Map<string, string>(parts.map((part) => [part.type, part.value]));
  const date = [values.get('year'), values.get('month'), values.get('day')].join('-');
  const clock = [values.get('hour'), values.get('minute'), values.get('second')].join(':');
  const offset = values.get('timeZoneName')?.replace('GMT', '') || '+00:00';
  return { date, clock, offset, instant: date + 'T' + clock + offset };
}

export function calendarWindow(now: number, days: 7 | 30, zone: string): CalendarWindow {
  return { now, days, zone, first: partsAt(now, zone).date };
}

/** Convert real instants to the calendar's own zone. Resolve offset-less local
 * times only if there is exactly one possible instant, including on DST days. */
export function localInstant(value: unknown, zone: string): string | null {
  if (typeof value !== 'string' || !validDay(value.slice(0, 10))) return null;
  const parsed =
    /^(\d{4}-\d{2}-\d{2}T(?:[01]\d|2[0-3]):[0-5]\d)(?::([0-5]\d)(?:\.\d{1,9})?)?(Z|[+-](?:0\d|1[0-4]):[0-5]\d)?$/.exec(
      value,
    );
  if (!parsed) return null;
  const wall = parsed[1] + ':' + (parsed[2] ?? '00');
  if (parsed[3]) return partsAt(Date.parse(wall + parsed[3]), zone).instant;
  const approximate = Date.parse(wall + 'Z');
  const offsets = new Set([-1, 1].map((day) => partsAt(approximate + day * 86400000, zone).offset));
  const possible = [...offsets]
    .map((offset) => wall + offset)
    .filter((time) => partsAt(Date.parse(time), zone).instant === time);
  return possible.length === 1 ? possible[0] : null;
}

export interface PublicFacts {
  provider: string;
  title: unknown;
  venue: unknown;
  url: unknown;
  start: unknown;
  end?: unknown;
  dateOnly?: boolean;
  price?: number | null;
  category?: unknown;
  audience?: unknown;
  family?: boolean;
  ageRange?: unknown;
}

function audience(facts: PublicFacts, title: string) {
  if (
    facts.audience === 'Adults' ||
    /\b(1[89]|21)\s*\+|adults? only|adultes seulement/i.test(title)
  )
    return { audience: 'Adults · check age limits' };
  if (typeof facts.ageRange === 'string' && facts.ageRange.trim()) {
    const age = /^(\d{1,2})(?:[-–](\d{1,3})|\+)$/.exec(facts.ageRange.trim());
    if (!age) return { audience: 'Check age limits' };
    const minAge = Number(age[1]);
    const maxAge = Number(age[2] ?? 120);
    if (minAge > maxAge || maxAge > 120) return { audience: 'Check age limits' };
    return { minAge, maxAge, audience: 'Ages ' + age[0] };
  }
  if (facts.audience === 'All ages' || /\b(all[ -]ages|tous (les )?âges)\b/i.test(title))
    return { minAge: 0, maxAge: 120, audience: 'All ages' };
  return {
    audience: label(facts.audience, 100) ?? 'Check age limits',
    ...(facts.family ? { minAge: 0 } : {}),
  };
}

export function listing(facts: PublicFacts, window: CalendarWindow): SearchEvent | undefined {
  const { provider, dateOnly } = facts;
  const title = label(facts.title);
  const venue = label(facts.venue);
  const url = publicLink(facts.url);
  if (
    !title ||
    !venue ||
    !url ||
    unavailable(title) ||
    unavailable(venue) ||
    missingVenue.test(venue)
  )
    return;
  const start = dateOnly
    ? typeof facts.start === 'string' && validDay(facts.start)
      ? facts.start
      : null
    : localInstant(facts.start, window.zone);
  if (
    !start ||
    start.slice(0, 10) < window.first ||
    start.slice(0, 10) >= addDays(window.first, window.days)
  )
    return;
  if (!dateOnly && Date.parse(start) < window.now) return;
  const end = facts.end == null || dateOnly ? null : localInstant(facts.end, window.zone);
  if (
    !dateOnly &&
    facts.end != null &&
    (!end || Date.parse(end) <= Date.parse(start) || Date.parse(end) - Date.parse(start) > 86400000)
  )
    return;
  const price = facts.price;
  return {
    provider,
    title,
    venue,
    url,
    start,
    end,
    minutes: null,
    verifiedToday: false,
    interests: [],
    price: typeof price === 'number' && Number.isFinite(price) && price >= 0 ? price : null,
    category: label(facts.category, 120),
    ...audience(facts, title),
  };
}

// Keep dates and venues distinct even for recurring performances at the same listing URL.
export function eventKey(item: SearchEvent) {
  // The two city calendars omit the Toronto suffix shown on regional cards.
  const venue =
    item.provider === 'Artsdata' || item.provider === 'Togather'
      ? item.venue.replace(/ · Toronto(?: ON)?$/, '')
      : item.venue;
  return item.start + '|' + fold(venue) + '|' + fold(item.title);
}

export function distinct(events: SearchEvent[]) {
  const titles = new Set<string>();
  return events
    .sort((a, b) => a.start.localeCompare(b.start))
    .filter((item) => {
      const name = eventKey(item);
      if (titles.has(name)) return false;
      titles.add(name);
      return true;
    });
}
