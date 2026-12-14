import type { Area } from './areas';
import type { CalendarPage, CalendarWindow } from './calendar-facts';
import { calgaryCalendar, edmontonCalendar } from './city-calendars';
import { ottawaRecreation } from './ottawa-recreation';
import {
  artsCalendar,
  ottawaCalendar,
  torontoCalendar,
  type Domain,
  type Provider,
} from './public-feeds';
import { quebecCalendar } from './quebec-calendar';

// Structured-cloneable settings. The parser can be selected on either thread,
// without passing a fetch function, household or search text to the worker.
export type CalendarSource =
  | { kind: 'arts'; area: Area }
  | { kind: 'toronto'; area: Area; topic: Domain; cursor?: string }
  | { kind: 'ottawa' | 'ottRec' | 'quebec' | 'calgary' | 'edmonton' };

export function providerFor(source: CalendarSource, range: CalendarWindow): Provider {
  switch (source.kind) {
    case 'arts':
      return artsCalendar(source.area);
    case 'toronto':
      return torontoCalendar(source.area, source.topic, range, source.cursor);
    case 'ottawa':
      return ottawaCalendar;
    case 'ottRec':
      return ottawaRecreation;
    case 'quebec':
      return quebecCalendar;
    case 'calgary':
      return calgaryCalendar;
    case 'edmonton':
      return edmontonCalendar(range);
  }
}

export interface PageRequest {
  source: CalendarSource;
  range: CalendarWindow;
  text: string;
}

export function parsePage({ source, range, text }: PageRequest): CalendarPage {
  const provider = providerFor(source, range);
  const content: unknown = provider.accept === 'text/csv' ? text : JSON.parse(text);
  return { provider: provider.name, ...provider.parse(content, range) };
}
