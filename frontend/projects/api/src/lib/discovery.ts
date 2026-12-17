import { instant, validFacts, validTimes, validZone } from './facts';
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

function validEvent(item: DiscoveryEvent): boolean {
  return (
    validFacts(item) &&
    validTimes(item.start, item.end) &&
    Number.isInteger(item.minutes) &&
    item.minutes >= 0 &&
    typeof item.verifiedToday === 'boolean'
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
