import type { Attempt, Source } from './jobs-api';

const hour = 3600000;

/** When the next scheduled run starts, how many there are in a day, and the time it is now. */
export interface Timetable {
  now: string;
  next: string | null;
  daily: number;
}

/** What to say of a source that gave no reason of its own. */
export const reasons: Record<string, string> = {
  Failed: 'The last read failed',
  Degraded: 'Some events were left out',
  Stale: 'No new data for two days',
  Empty: 'Read, but it had no events',
  'Never run': 'Not read yet',
  'Awaiting approval': 'Awaiting approval',
};
/** The tone of a status. One without is violet: a source to check. */
export const tones: Record<string, string> = {
  Healthy: 'good',
  Failed: 'bad',
  Paused: 'quiet',
  'Awaiting approval': 'quiet',
  'Not connected': 'quiet',
};

/** A length of time in its largest whole unit. */
function span(ms: number) {
  if (ms < hour) return Math.max(1, Math.round(ms / 60000)) + ' min';
  return ms < 48 * hour ? Math.floor(ms / hour) + ' h' : Math.floor(ms / hour / 24) + ' days';
}
/** A moment, in the reader's own zone or in UTC. */
export function stamp(value: unknown, utc: boolean) {
  if (!value) return 'Unknown';
  const d = new Date(String(value));
  return utc
    ? d.toISOString().slice(0, 16).replace('T', ' ') + ' UTC'
    : d.toLocaleString('en-CA', {
        month: 'short',
        day: 'numeric',
        hour: 'numeric',
        minute: '2-digit',
        timeZoneName: 'short',
      });
}
/** How long something took. Null when either end was never recorded. */
export function length(from: unknown, to: unknown) {
  if (!from || !to) return null;
  const seconds = Math.round((Date.parse(String(to)) - Date.parse(String(from))) / 1000);
  if (seconds < 60) return seconds + ' s';
  return `${Math.floor(seconds / 60)} min${seconds % 60 ? ` ${seconds % 60} s` : ''}`;
}
export function ago(date: unknown, now: string) {
  return date ? span(Date.parse(now) - Date.parse(String(date))) + ' ago' : 'never';
}
export function schedule(s: Source, { daily }: Timetable) {
  if (s.status === 'Paused') return 'Paused';
  if (!s['enabled']) return 'Not yet';
  return daily === 1 ? 'Once a day' : daily ? `${daily} times a day` : 'By hand';
}
/** A source that is not due yet waits for a later run than the next one. */
export function next(s: Source, { now, next }: Timetable) {
  if (!next || !s['enabled']) return '';
  return 'in ' + span(Math.max(Date.parse(next), Date.parse(s.nextDue ?? next)) - Date.parse(now));
}
export function again(s: Source) {
  return ['Failed', 'Degraded'].includes(s.status);
}
/** What a read changed, in as many words as it needs. */
export function changes(a: Attempt) {
  if (a.status === 'Failed' || a.status === 'Skipped') return String(a['reason'] ?? a.status);
  if (a['added'] == null) return `${a['checked'] ?? 0} read`;
  return [
    `+${a['added']} new`,
    `${a['updated'] ?? 0} updated`,
    a['removed'] && `${a['removed']} removed`,
    a['rejected'] && `${a['rejected']} rejected`,
  ]
    .filter(Boolean)
    .join(' · ');
}
