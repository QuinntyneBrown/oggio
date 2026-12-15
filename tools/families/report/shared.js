'use strict';

const byId = id => document.getElementById(id);
const nf = new Intl.NumberFormat('en-CA');
const plural = (n, word, many = word + 's') => nf.format(n) + ' ' + (n === 1 ? word : many);
const fold = s => s.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
const money = x => '$' + Number(x).toFixed(2).replace(/\.00$/, '');
const bar = values => values.filter(Boolean).join(' · ');
const stamp = (t, zone, options) => new Date(t).toLocaleString('en-CA', { timeZone: zone, ...options });
const day = (t, zone) => stamp(t, zone, { weekday: 'short', month: 'short', day: 'numeric' });
const time = (t, zone) => stamp(t, zone, { hour: 'numeric', minute: '2-digit' }).replaceAll('.', '').toLowerCase();
const dated = (t, zone, year = false) => stamp(t, zone, { month: 'short', day: 'numeric', year: year ? 'numeric' : undefined });
const localDate = (d, year) => dated(d + 'T12:00:00Z', 'UTC', year);
const tag = (text, tone = '') => element('span', 'tag ' + tone, text);
const line = (...items) => element('p', 'muted', bar(items));

function element(name, style, ...contents) {
  const node = document.createElement(name);
  if (style) node.className = style;
  node.append(...contents.filter(x => x != null && x !== '' && x !== false));
  return node;
}

function button(label, action, style = '') {
  const b = element('button', style, label);
  b.type = 'button';
  b.addEventListener('click', action);
  return b;
}

function link(url, name) {
  if (!url || !url.startsWith('https://')) return null;
  const a = element('a', 'source', name + ' ↗');
  a.href = url;
  a.rel = 'noopener noreferrer';
  a.target = '_blank';
  return a;
}

function disclosure(label, ...body) {
  return element('details', '', element('summary', '', label), ...body);
}

function admission(event, actual) {
  const price = event.price ?? actual.price;
  if (event.price != null && actual.price != null && event.price !== actual.price) return 'Check price difference';
  if (actual.donationRequested) return 'Donation requested';
  if (price === 0) return 'Free admission';
  const q = actual.quote;
  if (q?.minimum != null) {
    const amount = q.maximum == null ? 'From ' + money(q.minimum) :
      money(q.minimum) + (q.maximum === q.minimum ? '' : '–' + money(q.maximum));
    return bar([amount, q.extras]);
  }
  return price == null ? 'Check price' : money(price) + ' listed';
}

function match(check) {
  if (check.rank) return tag('Exact · #' + check.rank, 'good');
  if (check.originalRank) return tag('Publisher venue · #' + check.originalRank);
  if (check.calendar === 'exact' || check.calendar === 'publisher') return tag('Filtered out', 'attention');
  if (check.pendingAudience) return tag('Check ages', 'attention');
  if (check.organizerRank) return tag('Organizer link · #' + check.organizerRank, 'attention');
  if (check.unconfirmedEndRank) return tag('End unconfirmed', 'attention');
  const issue = { absent: 'Missing', start: 'Different start', end: 'Different end' };
  return tag(issue[check.status], 'attention');
}

function outing(label, event, profile, row, check, actual = event) {
  const tz = row.zone || 'UTC';
  const starts = day(event.start, tz) + ' · ' + time(event.start, tz);
  const ends = event.end ? ' – ' + (day(event.start, tz) === day(event.end, tz) ? '' : day(event.end, tz) + ' ') +
    time(event.end, tz) : ' · End unlisted';
  const mode = profile.mode === 'walk' ? 'walk' : profile.mode === 'drive' ? 'drive' : 'trip';
  const minutes = event.minutes ?? actual.minutes;
  const walking = mode === 'walk' && (actual.walking || event.walking);
  const evidence = actual.facility;
  const care = actual.supervision;
  const trip = event.reviewTrip ?? actual.trip;
  const at = value => day(value, tz) === day(event.start, tz) ? time(value, tz) : day(value, tz) + ' at ' + time(value, tz);
  const sourceLinks = element('div', 'links',
    link(event.url, event.source || event.provider || 'Event page'),
    actual.url !== event.url && link(actual.url, 'Calendar listing'),
    actual.organizer !== event.url && actual.organizer !== actual.url && link(actual.organizer, 'Organizer'),
    actual.venueCalendar !== event.url && actual.venueCalendar !== actual.url && link(actual.venueCalendar, 'Venue calendar'),
    actual.secondSource !== event.url && actual.secondSource !== actual.organizer && link(actual.secondSource, 'Second source'),
    actual.earlier && link(actual.earlier.url, 'Earlier session'),
    actual.conflict && link(actual.conflict.page, 'Check start time'),
    care && link(care.page, 'Pool rules'), evidence && link(evidence.page, 'Facility notices'));
  const warnings = [];
  if (actual.programmeWindow) {
    const { start, end } = actual.programmeWindow;
    const until = (day(start, tz) === day(end, tz) ? '' : day(end, tz) + ' ') + time(end, tz);
    warnings.push('The programme runs from ' + time(start, tz) + ' to ' + until +
      '. Confirm when this session finishes.');
  }
  if (walking && walking.pathMinutes == null) warnings.push('No connected path found. Confirm the walk before leaving.');
  if (Date.parse(event.start) <= Date.parse(row.asOf)) warnings.push('Already started when this search ran.');
  else if (Date.parse(event.start) <= Date.now()) warnings.push('This start time has passed.');
  else if (trip?.leaveBy && Date.parse(trip.leaveBy) < Date.now()) warnings.push('The suggested departure time has passed.');
  if (actual.registerBy && Number.isFinite(Date.parse(actual.registerBy))) {
    const label = Date.parse(actual.registerBy) <= Date.now() ? 'Registration closed on ' : 'Register by ';
    warnings.push(label + day(actual.registerBy, tz) + ' at ' + time(actual.registerBy, tz) + '.');
  }
  if (actual.conflict) warnings.push('Another listing gives ' + time(actual.conflict.otherStart, tz) +
    '. Confirm the start with the organizer.');
  if (actual.publisherUpdatedAt && row.asOf &&
      (actual.confidence === 'Check availability' || Date.parse(row.asOf) - Date.parse(actual.publisherUpdatedAt) >= 48 * 3600000))
    warnings.push('The publisher last updated this record on ' + dated(actual.publisherUpdatedAt, tz, true) +
      '. Check registration and space with the organizer.');
  if (actual.earlier) warnings.push('Check whether you need to attend “' + actual.earlier.title + '” on ' +
    day(actual.earlier.start, tz) + ' at ' + time(actual.earlier.start, tz) + ' first.');
  if (evidence && (evidence.status !== 'NoneListed' && evidence.status !== 'Unknown'))
    warnings.push(evidence.status === 'ClosureReported' ? 'The facility reported a closure. Check with the operator before leaving.' :
      'Check the facility notice for affected dates and activities.');
  if (check?.originalRank) warnings.push('The calendar displays the venue as ' + actual.venue + '.');
  if (check?.pendingAudience)
    warnings.push('The organizer published this time without age guidance. Confirm that all the children can attend.');
  if (check?.organizerRank) warnings.push('The organizer link agrees. The returned title is “' + actual.title + '”.');
  const footnotes = [event.note, actual.audience, actual.confidence,
    actual.publisherVenue && actual.publisherVenue !== event.venue && 'Publisher venue · ' + actual.publisherVenue,
    actual.provider && actual.provider !== (event.source || event.provider) && actual.provider,
    actual.publisherUpdatedAt && 'Publisher update on ' + dated(actual.publisherUpdatedAt, tz, true), actual.verifiedAt &&
    'Schedule checked ' + day(actual.verifiedAt, tz) + ' at ' + time(actual.verifiedAt, tz),
    actual.interests?.length && actual.interests.join(', ')].filter(Boolean);
  return element('div', 'outing',
    element('div', 'between', element('div', 'eyebrow', label), check && match(check)),
    element('h3', '', event.title),
    element('p', 'slot', starts, ends),
    element('p', 'location', event.venue),
    line(minutes != null && minutes + ' min ' + mode, admission(event, actual)),
    trip?.travelMinutes > minutes && line('Allow ' + trip.travelMinutes + ' min each way with the travel buffer.'),
    walking && walking.pathMinutes != null && line('Mapped paths ' + walking.pathMinutes + ' min',
      'Usual estimate ' + walking.usualMinutes + ' min'),
    care && line('Plan for ' + plural(care.caregiversToPlanFor, 'caregiver') + ' in the water'),
    trip?.leaveBy && line('Leave by ' + at(trip.leaveBy), trip.homeAt && 'Home around ' + at(trip.homeAt)),
    event.reviewTrip?.arrival > 0 && line('Includes ' + plural(trip.arrival, 'minute') + ' to arrive early.'),
    warnings.length > 0 && element('p', 'warning', warnings.join(' ')),
    sourceLinks,
    event.reading?.length && disclosure('Plan your visit', ...event.reading.map(item =>
      element('div', 'reading', link(item.address, item.label), item.summary && line(item.summary)))),
    footnotes.length > 0 && disclosure('Details', ...footnotes.map(t => line(t))));
}

function footer(sources) {
  if (sources?.length) {
    const entries = sources.map(c => element('li', '', link(c.address, c.label), c.summary && ' ' + c.summary));
    byId('map-credit').after(disclosure('Sources and credits', element('ul', '', ...entries)));
  }
  byId('print').onclick = () => window.print();
}
