'use strict';

// Run the same predicate in Node tests and in the offline page.
function selectOutings(options, filters, now = Date.now()) {
  const fold = s => s.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
  const words = fold(filters.query || '').trim().split(/\s+/u).filter(Boolean);
  const travel = o => o.trip?.travelMinutes ?? o.minutes;
  const matches = options.filter(o => {
    if (filters.upcoming) {
      const leave = o.trip ? Date.parse(o.trip.leaveBy) : Date.parse(o.start) - travel(o) * 60000;
      if (leave < now || Date.parse(o.start) <= now || (o.registerBy && Date.parse(o.registerBy) <= now)) return false;
    }
    if (filters.date && filters.date !== o.date) return false;
    if (filters.minutes != null && travel(o) > filters.minutes) return false;
    if (filters.known && !o.end) return false;
    if (filters.free && (o.price !== 0 || o.donationRequested)) return false;
    if (filters.interests?.some(i => !o.interests.includes(i))) return false;
    const text = fold([o.title, o.venue, o.publisherVenue].filter(Boolean).join(' '));
    return words.every(word => text.includes(word));
  });
  if (filters.order === 'soon') matches.sort((a, b) => Date.parse(a.start) - Date.parse(b.start));
  if (filters.order === 'short') matches.sort((a, b) => travel(a) - travel(b));
  if (!filters.distinct) return matches;
  const titles = new Set();
  return matches.filter(o => {
    const title = o.title.normalize('NFC').trim().replace(/\s+/gu, ' ').toUpperCase();
    if (titles.has(title)) return false;
    titles.add(title);
    return true;
  });
}

if (typeof module !== 'undefined') module.exports = selectOutings;
