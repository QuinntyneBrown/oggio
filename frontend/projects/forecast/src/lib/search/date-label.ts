import { formatDate } from '@angular/common';

/** A date as people write it, such as "Tue, Feb 16", with the year unless it is this year. */
export function dateLabel(date: string, today: string, format = 'EEE, MMM d') {
  const day = date.slice(0, 10);
  return formatDate(day, day.slice(0, 4) === today.slice(0, 4) ? format : format + ', y', 'en');
}
