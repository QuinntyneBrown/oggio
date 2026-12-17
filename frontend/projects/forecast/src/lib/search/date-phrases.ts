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
const monthNumber = (month: string) =>
  months.findIndex((value) => value.startsWith(month)) + 1;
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
// March Break is a week, not the month.
const wholeMonth = new RegExp(
  '\\b(?:(in|during|this|next)\\s+)?' + name + '\\b\\.?(?:\\s+(\\d{4})\\b)?(?!\\s+break\\b)',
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

function dateOf(year: number, month: number, day: string | number) {
  return [year, String(month).padStart(2, '0'), String(day).padStart(2, '0')].join('-');
}

function endOfMonth(start: string) {
  return addDays(addDays(start, 31).slice(0, 8) + '01', -1);
}

/** Without a year, a date means the soonest one that has not gone by. */
function soonest(range: (year: number) => [string, string], first: string) {
  let year = Number(first.slice(0, 4)) - 1;
  while (range(year)[1] < first) year++;
  return range(year);
}

function valid(date: string) {
  return Number.isFinite(Date.parse(date)) && addDays(date, 0) === date;
}

// Keep date phrases in the sentence so that "except Dec 25" still negates the
// date. Resolve month/day without the device's locale, clock or current year.
export function datePhrases(text: string, first: string, days: number) {
  const spans = new Map<string, string[]>();
  const monthEnd = endOfMonth(first.slice(0, 8) + '01');
  const nextMonth = addDays(monthEnd, 1);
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
        const from = monthNumber(month);
        const to = otherMonth ? monthNumber(otherMonth) : from;
        const later = to < from ? 1 : 0;
        const range = (starts: number): [string, string] => [
          dateOf(starts, from, day),
          dateOf(Number(otherYear ?? starts + later), to, otherDay ?? day),
        ];
        if (year) return span(...range(Number(year)));
        return span(...(otherYear ? range(Number(otherYear) - later) : soonest(range, first)));
      },
    )
    .replace(
      /\b(?:over\s+|in\s+)?(?:the\s+)?next\s+(\d{1,2})\s+(days?|weeks?)\b/g,
      (_, n: string, unit: string) =>
        span(first, addDays(first, Number(n) * (unit.startsWith('week') ? 7 : 1) - 1)),
    )
    .replace(/\b(this|next) month\b/g, (_, which: string) =>
      which === 'this' ? span(first, monthEnd) : span(nextMonth, endOfMonth(nextMonth)),
    )
    .replace(wholeMonth, (words: string, which?: string, month?: string, year?: string) => {
      // On its own a month can be part of a name, such as a play by August Wilson.
      if (!which && !year) return words;
      const range = (year: number): [string, string] => {
        const start = dateOf(year, monthNumber(month!), 1);
        return [start, endOfMonth(start)];
      };
      if (year) return span(...range(Number(year)));
      // "Next December" said in December means next year's.
      return span(...soonest(range, which === 'next' ? nextMonth : first));
    });
  return { words, spans };
}
