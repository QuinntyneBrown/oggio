/** A film's runtime as its cards and its page write it: "1h 52m", "2h" or "45m". 0 is unknown and reads "". */
export function filmRuntime(minutes: number) {
  return [
    Math.floor(minutes / 60) ? Math.floor(minutes / 60) + 'h' : '',
    minutes % 60 ? (minutes % 60) + 'm' : '',
  ]
    .join(' ')
    .trim();
}

/** A film's opening day the short way, such as "Fri, Dec 25". The date is read as written. */
export function filmOpening(release: string) {
  return new Intl.DateTimeFormat('en-US', {
    weekday: 'short',
    month: 'short',
    day: 'numeric',
    timeZone: 'UTC',
  }).format(Date.parse(release));
}
