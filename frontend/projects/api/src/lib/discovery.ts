import type { PublicScore } from './score';
export interface CalendarEvent {
  title: string;
  venue: string;
  url: string;
  /** ISO with an explicit offset in the calendar's local zone. */
  start: string;
  end: string | null;
  price: number | null;
  category: string | null;
  interests: string[];
  audience: string | null;
  provider: string | null;
  /** Public audience bounds. Absent for calendars with no age information. */
  minAge?: number;
  maxAge?: number;
}

export interface DiscoveryEvent extends CalendarEvent {
  id?: string;
  score?: PublicScore;
  minAge: number;
  maxAge: number;
  minutes: number;
  verifiedToday: boolean;
  confidence: string;
}

export interface DiscoveryWindow {
  asOf: string;
  days: 7 | 30;
  timeZone: string;
  travel: 'drive' | 'walk';
  travelLimit: number;
  checkedCount: number;
  awaitingCalendars?: boolean;
  events: DiscoveryEvent[];
}

function instant(value: unknown): value is string {
  return (
    typeof value === 'string' &&
    /^\d{4}-\d{2}-\d{2}T(?:[01]\d|2[0-3]):[0-5]\d(?::[0-5]\d(?:\.\d{1,7})?)?(?:Z|[+-](?:0\d|1[0-4]):[0-5]\d)$/.test(
      value,
    ) &&
    Number.isFinite(Date.parse(value)) &&
    new Date(value.slice(0, 10)).toISOString().slice(0, 10) === value.slice(0, 10)
  );
}

function validZone(value: unknown) {
  if (typeof value !== 'string' || !value.trim()) return false;
  try {
    new Intl.DateTimeFormat('en', { timeZone: value });
    return true;
  } catch {
    return false;
  }
}

function validEvent(item: DiscoveryEvent): boolean {
  const link = typeof item?.url === 'string' ? URL.parse(item.url) : null;
  return (
    !!link &&
    link.protocol === 'https:' &&
    !link.port &&
    /\.[a-z]{2,}\.?$/i.test(link.hostname) &&
    !/\.(?:local|internal|localhost|test|invalid)\.?$/i.test(link.hostname) &&
    item.url.length <= 2048 &&
    !link.username &&
    !link.password &&
    typeof item.title === 'string' &&
    !!item.title.trim() &&
    item.title.length <= 240 &&
    typeof item.venue === 'string' &&
    !!item.venue.trim() &&
    item.venue.length <= 240 &&
    instant(item.start) &&
    (item.end === null ||
      (instant(item.end) &&
        Date.parse(item.end) > Date.parse(item.start) &&
        Date.parse(item.end) - Date.parse(item.start) <= 86400000)) &&
    Number.isInteger(item.minutes) &&
    item.minutes >= 0 &&
    Number.isInteger(item.minAge) &&
    Number.isInteger(item.maxAge) &&
    item.minAge >= 0 &&
    item.maxAge >= item.minAge &&
    item.maxAge <= 120 &&
    (item.price === null || (Number.isFinite(item.price) && item.price >= 0)) &&
    Array.isArray(item.interests) &&
    item.interests.every((term) => typeof term === 'string') &&
    typeof item.verifiedToday === 'boolean' &&
    [item.category, item.provider, item.audience].every(
      (field) => field === null || typeof field === 'string',
    )
  );
}

export function readDiscovery(value: unknown, expectedDays?: number): DiscoveryWindow {
  const data = value as DiscoveryWindow;
  if (
    !instant(data?.asOf) ||
    ![7, 30].includes(data.days) ||
    !['drive', 'walk'].includes(data.travel) ||
    !Number.isInteger(data.travelLimit) ||
    data.travelLimit < 1 ||
    !Number.isSafeInteger(data.checkedCount) ||
    (data.awaitingCalendars !== undefined && typeof data.awaitingCalendars !== 'boolean') ||
    (expectedDays !== undefined && data.days !== expectedDays) ||
    !validZone(data.timeZone) ||
    !Array.isArray(data.events) ||
    data.events.length > data.checkedCount
  ) {
    throw new Error('Incomplete discovery response');
  }
  // Bound the local date index to this window even across changes of UTC offset.
  const first = data.asOf.slice(0, 10);
  const until = new Date(Date.parse(first) + data.days * 86400000).toISOString().slice(0, 10);
  if (
    !data.events.every(
      (item) =>
        validEvent(item) &&
        item.minutes <= data.travelLimit &&
        item.start.slice(0, 10) >= first &&
        item.start.slice(0, 10) < until,
    )
  )
    throw new Error('Invalid discovery event');
  return data;
}
