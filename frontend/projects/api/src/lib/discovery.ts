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
    /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(?::\d{2}(?:\.\d{1,7})?)?(?:Z|[+-]\d{2}:\d{2})$/.test(value) &&
    Number.isFinite(Date.parse(value))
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
    ['http:', 'https:'].includes(link.protocol) &&
    !link.username &&
    !link.password &&
    typeof item.title === 'string' &&
    !!item.title.trim() &&
    typeof item.venue === 'string' &&
    !!item.venue.trim() &&
    instant(item.start) &&
    (item.end === null || (instant(item.end) && Date.parse(item.end) > Date.parse(item.start))) &&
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
    !Number.isInteger(data.checkedCount) ||
    (data.awaitingCalendars !== undefined && typeof data.awaitingCalendars !== 'boolean') ||
    (expectedDays !== undefined && data.days !== expectedDays) ||
    !validZone(data.timeZone) ||
    !Array.isArray(data.events) ||
    data.events.length > data.checkedCount ||
    !data.events.every((item) => validEvent(item) && item.minutes <= data.travelLimit)
  ) {
    throw new Error('Incomplete discovery response');
  }
  return data;
}
