const months = [
  'january',
  'february',
  'march',
  'april',
  'may',
  'june',
  'july',
  'august',
  'september',
  'october',
  'november',
  'december',
];
const name = '(' + [...months, ...months.map((month) => month.slice(0, 3)), 'sept'].join('|') + ')';
const day = '(\\d{1,2})(?:st|nd|rd|th)?\\b(?!:\\d)(?:,?\\s+(\\d{4})\\b)?';
const weekday =
  '(?:(?:mon(?:day)?|tue(?:sday)?|wed(?:nesday)?|thu(?:rsday)?|fri(?:day)?|sat(?:urday)?|sun(?:day)?)\\.?,?\\s+)?';
const named = new RegExp(
  '\\b' +
    weekday +
    name +
    '\\.?\\s+' +
    day +
    '(?:\\s*(?:[-–—]|to\\b|through\\b)\\s*' +
    weekday +
    '(?:' +
    name +
    '\\.?\\s+)?' +
    day +
    ')?',
  'g',
);
// Interpret only an unambiguous, fixed calendar day. Keep "Christmas market"
// and similar event names as ordinary text searches throughout the season.
const holidays: Record<string, string> = {
  'new years day': 'january 1',
  'valentines day': 'february 14',
  'canada day': 'july 1',
  'remembrance day': 'november 11',
  'christmas eve': 'december 24',
  'christmas day': 'december 25',
  'boxing day': 'december 26',
  'new years eve': 'december 31',
};
const holiday = new RegExp('\\b(?:' + Object.keys(holidays).join('|') + ')\\b', 'g');

export function addDays(day: string, increment: number) {
  const value = new Date(day + 'T00:00:00Z');
  value.setUTCDate(value.getUTCDate() + increment);
  return value.toISOString().slice(0, 10);
}

function resolve(month: string, day: string, year: string | undefined, start: string) {
  const number = months.findIndex((value) => value.startsWith(month)) + 1;
  const localYear = Number(start.slice(0, 4)) + (number < Number(start.slice(5, 7)) ? 1 : 0);
  return [year ?? localYear, String(number).padStart(2, '0'), day.padStart(2, '0')].join('-');
}

function valid(date: string) {
  return Number.isFinite(Date.parse(date)) && addDays(date, 0) === date;
}

// Keep date phrases in the sentence so that "except Dec 25" still negates the
// date. Resolve month/day without the device's locale, clock or current year.
export function datePhrases(text: string, first: string, days: 7 | 30) {
  const spans = new Map<string, string[]>();
  const horizon = addDays(first, days - 1);
  function span(start: string, end = start) {
    const dates = [];
    if (valid(start) && valid(end) && start <= end) {
      for (let offset = 0; offset < days; offset++) {
        const date = addDays(first, offset);
        if (date >= start && date <= end) dates.push(date);
      }
    }
    const key = 'calendarspan' + spans.size;
    // An invalid or out-of-window request must never broaden a search to all dates.
    spans.set(key, dates.length ? dates : ['No matching date']);
    return ' ' + key + ' ';
  }
  const words = text
    .replace(holiday, (phrase) => holidays[phrase])
    .replace(
      /\b(\d{4}-\d{2}-\d{2})\b(?:\s*(?:to\b|through\b|[-–—])\s*(\d{4}-\d{2}-\d{2})\b)?/g,
      (_, from: string, to?: string) => span(from, to),
    )
    .replace(
      named,
      (
        _,
        month: string,
        day: string,
        year?: string,
        otherMonth?: string,
        otherDay?: string,
        otherYear?: string,
      ) => {
        const start = resolve(month, day, year, first);
        return span(
          start,
          otherDay ? resolve(otherMonth || month, otherDay, otherYear, start) : start,
        );
      },
    )
    .replace(
      /\b(?:over\s+|in\s+)?(?:the\s+)?next\s+(\d{1,2})\s+(days?|weeks?)\b/g,
      (_, n: string, unit: string) =>
        span(first, addDays(first, Number(n) * (unit.startsWith('week') ? 7 : 1) - 1)),
    )
    .replace(/\b(this|next) month\b/g, (_, which: string) => {
      const start = first.slice(0, 8) + '01';
      const next = addDays(start, 31).slice(0, 8) + '01';
      return which === 'this' ? span(first, addDays(next, -1)) : span(next, horizon);
    });
  return { words, spans };
}
