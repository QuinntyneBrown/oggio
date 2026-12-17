// The catalogue's events are in Toronto, so score times read in the same clock.
const zone = 'America/Toronto';
const day = new Intl.DateTimeFormat('en-GB', {
  timeZone: zone,
  weekday: 'short',
  day: 'numeric',
  month: 'short',
});
const clock = new Intl.DateTimeFormat('en-GB', {
  timeZone: zone,
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
});

const field = new Intl.DateTimeFormat('sv-SE', {
  timeZone: zone,
  dateStyle: 'short',
  timeStyle: 'short',
});

/** A moment as a date and a time field hold it, "2026-06-15" and "07:00". */
export function dateAndTime(at: Date) {
  const [date, time] = field.format(at).split(' ');
  return { date, time };
}

/** "{day}, {HH:mm}" (L2-124), where the current day reads "Today". */
export function scoreTime(at: string) {
  const when = new Date(at);
  const name = day.format(when).replace(',', '');
  return `${name === day.format(new Date()).replace(',', '') ? 'Today' : name}, ${clock.format(when)}`;
}
