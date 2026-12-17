import type { PublicEvent } from './discovery';

// What every answer about events must get right before anything is shown or searched.

export function instant(value: unknown): value is string {
  return (
    typeof value === 'string' &&
    /^\d{4}-\d{2}-\d{2}T(?:[01]\d|2[0-3]):[0-5]\d(?::[0-5]\d(?:\.\d{1,7})?)?(?:Z|[+-](?:0\d|1[0-4]):[0-5]\d)$/.test(
      value,
    ) &&
    Number.isFinite(Date.parse(value)) &&
    new Date(value.slice(0, 10)).toISOString().slice(0, 10) === value.slice(0, 10)
  );
}

export function validZone(value: unknown) {
  if (typeof value !== 'string' || !value.trim()) return false;
  try {
    new Intl.DateTimeFormat('en', { timeZone: value });
    return true;
  } catch {
    return false;
  }
}

/** An event lasts at most a day. Its end can be unknown. */
export function validTimes(start: unknown, end: unknown) {
  if (!instant(start)) return false;
  if (end === null) return true;
  if (!instant(end)) return false;
  const length = Date.parse(end) - Date.parse(start);
  return length > 0 && length <= 86400000;
}

/** Everything the sessions of one activity share. */
export function validFacts(item: Omit<PublicEvent, 'start' | 'end'>): boolean {
  const link = typeof item?.url === 'string' ? URL.parse(item.url) : null;
  return (
    (item?.url === '' ||
      (!!link &&
        link.protocol === 'https:' &&
        !link.port &&
        /\.[a-z]{2,}\.?$/i.test(link.hostname) &&
        !/\.(?:local|internal|localhost|test|invalid)\.?$/i.test(link.hostname) &&
        item.url.length <= 2048 &&
        !link.username &&
        !link.password)) &&
    typeof item.title === 'string' &&
    !!item.title.trim() &&
    item.title.length <= 240 &&
    typeof item.venue === 'string' &&
    !!item.venue.trim() &&
    item.venue.length <= 240 &&
    Number.isInteger(item.minAge) &&
    Number.isInteger(item.maxAge) &&
    item.minAge >= 0 &&
    item.maxAge >= item.minAge &&
    item.maxAge <= 120 &&
    (item.price === null || (Number.isFinite(item.price) && item.price >= 0)) &&
    Array.isArray(item.interests) &&
    item.interests.every((term) => typeof term === 'string') &&
    [item.category, item.provider, item.audience].every(
      (field) => field === null || typeof field === 'string',
    )
  );
}
