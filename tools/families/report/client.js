'use strict';

const byId = id => document.getElementById(id);
const { rounds, profiles, credits: sources } = JSON.parse(byId('study').textContent);
const nf = new Intl.NumberFormat('en-CA');
const plural = (n, word, many = word + 's') => nf.format(n) + ' ' + (n === 1 ? word : many);
const fold = s => s.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
const money = x => '$' + Number(x).toFixed(2).replace(/\.00$/, '');
const bar = values => values.filter(Boolean).join(' · ');
const deadline = t => t < 60 ? t + 's' : Math.floor(t / 60) + 'm ' + Math.floor(t % 60) + 's';
const stamp = (t, zone, options) => new Date(t).toLocaleString('en-CA', { timeZone: zone, ...options });
const day = (t, zone) => stamp(t, zone, { weekday: 'short', month: 'short', day: 'numeric' });
const time = (t, zone) => stamp(t, zone, { hour: 'numeric', minute: '2-digit' }).replaceAll('.', '').toLowerCase();
const dated = (t, zone, year = false) => stamp(t, zone, { month: 'short', day: 'numeric', year: year ? 'numeric' : undefined });
const localDate = (d, year) => dated(d + 'T12:00:00Z', 'UTC', year);
const tag = (text, tone = '') => element('span', 'tag ' + tone, text);
const line = (...items) => element('p', 'muted', bar(items));
const hasEvidence = check => check.rank != null || check.originalRank != null;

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

let current = rounds.length - 1;
let selected = 0;
let analysis = false;
const round = () => rounds[current];
const zone = () => round().rows[0].zone || 'UTC';
const filter = byId('filter');
const query = byId('query');
const choices = byId('round');
rounds.forEach((_, i) => choices.add(new Option('Round ' + (i + 1) + ' of ' + rounds.length, i)));

const positions = new Map([
  ['first', 'Ranked first'],
  ['shortlisted', 'Second or third on shortlist'],
  ['below', 'Outside shortlist'],
  ['branch', 'Original branch only'],
  ['missing', 'No match'],
]);
for (const [key, label] of positions) byId('ranks').append(new Option(label, key));

function position(row) {
  const { rank, featured, originalRank } = row.picks[0].check;
  if (rank === 1) return 'first';
  if (rank != null) return featured ? 'shortlisted' : 'below';
  return originalRank != null ? 'branch' : 'missing';
}

function metric(label, count, total, note) {
  const progress = element('progress');
  progress.max = total;
  progress.value = count;
  progress.setAttribute('aria-label', label);
  return element('div', 'measure', element('h2', '', label),
    element('div', 'value', nf.format(count), element('span', '', ' / ' + nf.format(total))),
    progress, line(note));
}

function heading() {
  const r = round();
  const s = r.score;
  const first = r.rows[0];
  const locations = new Set(profiles.map(p => p.home));
  const shared = r.rows.every(row => row.from === first.from && row.through === first.through);
  const windowText = shared && first.from && first.through
    ? localDate(first.from) + ' – ' + localDate(first.through, true) : r.days && plural(r.days, 'day');
  byId('title').textContent = analysis ? 'Discovery results' : 'Family outings';
  byId('scope').textContent = bar([locations.size === 1 ? profiles[0].home : null,
    plural(profiles.length, 'family', 'families'), windowText]);
  byId('measures').replaceChildren(
    metric('Exact matches', s.exact, s.expected, 'Choices found for the right family'),
    metric('At least one match', s.any, s.assessed, 'Families with an exact choice'),
    metric('On the shortlist', s.primaryFeatured, s.assessed, 'Top pick in three distinct titles'),
    metric('Ranked first', s.primaryFirst, s.assessed, 'Top pick leads the automatic list'));
  byId('stamp').textContent = bar(['Round ' + (current + 1), 'Search on ' + dated(r.asOf, zone(), true) +
    ' at ' + time(r.asOf, zone()), zone(), r.listings != null && plural(r.listings, 'calendar entry', 'calendar entries')]);
  const credits = byId('map-credit');
  credits.hidden = !r.walkingMap;
  credits.replaceChildren(...[r.walkingMap?.attribution, link(r.walkingMap?.terms, 'Map data terms')].filter(Boolean));
  choices.value = current;
  byId('earlier').disabled = current === 0;
  byId('later').disabled = current === rounds.length - 1;
  byId('plans').setAttribute('aria-pressed', !analysis);
  byId('results').setAttribute('aria-pressed', analysis);
  byId('families').hidden = analysis;
  byId('analysis').hidden = !analysis;
}

function include(i) {
  const p = profiles[i];
  const row = round().rows[i];
  const checks = row.picks.map(x => x.check);
  const name = filter.value;
  if (name === 'unmatched' && checks.every(hasEvidence) ||
      name === 'audience' && !checks.some(c => c.pendingAudience) ||
      name === 'publisher' && !checks.some(c => c.originalRank != null) ||
      positions.has(name) && position(row) !== name || name === 'other' && checks[0].rank === 1 ||
      name === 'every' && !checks.every(c => c.rank != null) ||
      name === 'free' && p.admission !== 'free' || name === 'walk' && p.mode !== 'walk') return false;
  if (!query.value.trim()) return true;
  const events = row.picks.map(x => x.event).concat(row.suggestions);
  if (row.extra?.event) events.push(row.extra.event);
  if (row.backup?.event) events.push(row.backup.event);
  if (row.backup?.earlier) events.push(row.backup.earlier.event);
  const terms = fold([p.id, p.family, p.goal, p.home, p.interests,
    ...events.flatMap(e => [e.title, e.venue, e.source, e.provider])].join(' '));
  return fold(query.value.trim()).split(/\s+/).every(term => terms.includes(term));
}

function list() {
  const visible = profiles.map((_, i) => i).filter(include);
  if (!visible.includes(selected) && visible.length) selected = visible[0];
  byId('count').textContent = visible.length + ' of ' + plural(profiles.length, 'family', 'families');
  byId('clear').hidden = !query.value && filter.value === 'all';
  const nodes = visible.map(i => {
    const profile = profiles[i];
    const row = round().rows[i];
    const matches = row.picks.filter(x => x.check.rank).length;
    const missing = row.picks.some(x => !hasEvidence(x.check));
    const control = button(element('span', 'family-name', element('b', '', profile.family || profile.id),
      element('span', '', bar([profile.id, profile.interests?.split(',')[0]]))), () => {
      selected = i;
      for (const child of byId('list').children) child.setAttribute('aria-pressed', child === control);
      detail();
      if (window.matchMedia('(max-width: 760px)').matches) byId('detail').scrollIntoView({ block: 'start' });
    });
    const badge = tag(matches + '/' + row.picks.length, missing ? 'attention' : matches === row.picks.length ? 'good' : '');
    badge.title = 'Exact choices found';
    control.append(badge);
    control.setAttribute('aria-pressed', i === selected);
    return control;
  });
  const container = byId('list');
  container.replaceChildren(...nodes);
  const active = container.querySelector('[aria-pressed=true]');
  if (active) {
    const top = active.offsetTop;
    if (top < container.scrollTop || top + active.offsetHeight > container.scrollTop + container.clientHeight)
      container.scrollTop = top;
    detail();
  } else {
    byId('detail').replaceChildren(element('div', 'blank', element('h2', '', 'No families match'),
      line('Use fewer words or choose another filter.'), button('Clear filters', clear)));
  }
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
  if (Date.parse(event.start) <= Date.parse(round().asOf)) warnings.push('Already started when this search ran.');
  else if (Date.parse(event.start) <= Date.now()) warnings.push('This start time has passed.');
  else if (trip?.leaveBy && Date.parse(trip.leaveBy) < Date.now()) warnings.push('The suggested departure time has passed.');
  if (actual.registerBy && Number.isFinite(Date.parse(actual.registerBy))) {
    const label = Date.parse(actual.registerBy) <= Date.now() ? 'Registration closed on ' : 'Register by ';
    warnings.push(label + day(actual.registerBy, tz) + ' at ' + time(actual.registerBy, tz) + '.');
  }
  if (actual.conflict) warnings.push('Another listing gives ' + time(actual.conflict.otherStart, tz) +
    '. Confirm the start with the organizer.');
  if (actual.publisherUpdatedAt && round().asOf &&
      (actual.confidence === 'Check availability' || Date.parse(round().asOf) - Date.parse(actual.publisherUpdatedAt) >= 48 * 3600000))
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

function detail() {
  const p = profiles[selected];
  const r = round();
  const row = r.rows[selected];
  const panel = r.timing.panels[row.panel];
  const ages = p.ages?.toString().split(',').map(a => a === '0' ? 'under 1' : a);
  const people = bar([p.adults && plural(Number(p.adults), 'adult'),
    ages && (ages.length === 1 ? 'Child ' + (ages[0] === 'under 1' ? '' : 'age ') : 'Ages ') + ages.join(', ')]);
  const budget = { any: 'Any fee', 'prefer-free': 'Prefers free', free: 'Free only' }[p.admission];
  const constraints = [
    people, p.minutes && p.mode && p.minutes + ' min ' + p.mode,
    p.days && (p.days === '*' ? 'Any day' : p.days.replaceAll(',', ', ')),
    p.earliest && p.latest && p.earliest + '–' + p.latest + ' starts', budget,
  ].filter(Boolean);
  const main = element('div', 'profile',
    element('div', 'between', element('h2', '', p.family || p.id), element('span', 'code', bar([p.id, p.home]))),
    p.goal && element('p', 'goal', p.goal),
    element('div', 'chips', ...constraints.map(x => tag(x, 'subtle'))),
    p.interests && line('Interests in order', p.interests.replaceAll(',', ' → ')),
    p.mode === 'walk' && line(r.walkingMap?.notice ||
      'These walking times use approximate distances. Check for detours before relying on them.'));
  const picks = row.picks.map(({ event, check, actual, retry }, index) => {
    const card = outing(index === 0 ? 'First choice' : index === 1 ? 'Alternative' : 'Option ' + (index + 1), event, p, row, check, actual);
    if (retry) card.append(element('div', 'between', line('Separate retry'), match(retry)));
    return card;
  });
  const journeys = row.suggestions.map((e, i) => outing('Suggestion ' + (i + 1), e, p, row));
  const backup = row.backup;
  const extra = row.extra;
  const recommendation = row.picks[0].check;
  const summary = recommendation.rank === 1 ? 'The automatic first suggestion matches the first choice.' :
    recommendation.featured ? 'The first choice appears on the automatic shortlist.' :
    recommendation.rank ? 'The first choice is eligible, outside the three suggested titles.' :
    'The first choice has no exact match in the eligible list.';
  const tz = row.zone || 'UTC';
  byId('detail').replaceChildren(...[
    main, element('div', 'picks', ...picks),
    row.judgement && element('div', 'reason', element('h3', '', 'Why these fit'), element('p', '', row.judgement)),
    extra && disclosure((extra.kind || 'Extra option') + ' · unscored',
      extra.when && element('p', '', extra.when), link(extra.url, 'Check the venue'),
      extra.event && outing('Optional', extra.event, p, row)),
    element('div', 'shortlist',
      element('div', 'between', element('h3', '', 'Automatic shortlist'), tag(plural(row.eligible, 'eligible session'), 'subtle')),
      line(summary), journeys.length > 0 && element('div', 'cards', ...journeys)),
    backup && (backup.event ? disclosure('If the first automatic suggestion falls through',
      line('If you’re still at home on ' + day(backup.decisionAt, tz) + ' at ' + time(backup.decisionAt, tz) +
        ', this other venue allows at least ' + plural(backup.delay, 'minute') + ' to change plans.'),
      line('Leave by ' + time(backup.leaveBy, tz) + ' on ' + day(backup.leaveBy, tz) +
        '. Check school commitments, registration and space first.'),
      outing('Alternative at rank ' + backup.rank, backup.event, p, row)) :
      backup.earlier ? disclosure('Go earlier and keep the first suggestion in reserve',
        line('There’s no backup at the original departure time. To keep both options open, try this outing first.'),
        line('Leave by ' + time(backup.earlier.leaveBy, tz) + ' on ' + day(backup.earlier.leaveBy, tz) +
          '. If plans change, the original outing is still ahead on ' + day(backup.earlier.fallbackLeaveBy, tz) +
          '. Confirm availability before leaving.'),
        outing('Earlier option at rank ' + backup.earlier.rank, backup.earlier.event, p, row)) :
      line(row.suggestions.length ? 'No other venue passed the departure checks. Plan ahead.' :
        'No departure to check in this search.')),
    disclosure('Research record', line(row.seconds != null && deadline(Math.floor(row.seconds)) + ' observed',
      row.checked != null && plural(row.checked, 'candidate') + ' checked', panel.size && plural(panel.size, 'family', 'families') + ' in parallel'),
      panel.first && panel.through && line(day(panel.first, tz) + ' ' + time(panel.first, tz),
        'Closed ' + day(panel.through, tz) + ' ' + time(panel.through, tz), tz),
      panel.queries && element('ol', '', ...panel.queries.map(q => element('li', '', q.purpose || q.criterion)))),
  ].filter(Boolean));
}

function table(caption, headings, rows, highlight = current) {
  const tr = (values, heading) => element('tr', '', ...values.map((value, index) => {
    const cell = element(heading || !index ? 'th' : 'td', '', value ?? '—');
    if (cell.tagName === 'TH') cell.scope = heading ? 'col' : 'row';
    return cell;
  }));
  const container = element('div', 'scroll', element('table', '', element('caption', '', caption),
    element('thead', '', tr(headings, true)), element('tbody', '', ...rows.map((r, i) => {
      const row = tr(r);
      if (i === highlight) row.className = 'chosen';
      return row;
    }))));
  container.tabIndex = 0;
  container.setAttribute('role', 'region');
  container.setAttribute('aria-label', caption);
  return container;
}

function results() {
  const r = round();
  const s = r.score;
  const ratio = f => f && f.exact + ' / ' + f.expected;
  const select = i => button('Round ' + (i + 1), () => {
    setRound(i);
    byId('round').focus();
  });
  const quality = table('Exact recovery by round',
    ['Round', 'First set', 'Started¹', 'This set', 'Previous²', 'Any match', 'All choices', 'Distinct', 'Branch only'],
    rounds.map(({ fixed, score, previous }, i) => [select(i), ratio(fixed), fixed.started, ratio(score), ratio(previous),
      score.any, score.every, score.uniqueExact + ' / ' + score.unique, score.publisher.originalOnly]));
  const ranks = table('Where the first choice appeared', ['Round', ...positions.values()],
    rounds.map(({ rows }, i) => {
      const counts = new Map();
      for (const row of rows) {
        const key = position(row);
        counts.set(key, (counts.get(key) || 0) + 1);
      }
      return [select(i), ...Array.from(positions, ([key, label]) => {
        const count = counts.get(key);
        if (!count) return 0;
        const show = button(nf.format(count), () => {
          query.value = '';
          filter.value = key;
          analysis = false;
          setRound(i);
          filter.focus();
        });
        show.setAttribute('aria-label', plural(count, 'family', 'families') + ' · ' + label + ' · Round ' + (i + 1));
        return show;
      })];
    }));
  const bytes = t => t?.BodyBytes == null ? null : (t.UnknownSize ? '≥ ' : '') + (t.BodyBytes / 1e6).toFixed(1) + ' MB';
  const costs = table('Refresh cost and coverage',
    ['Round', 'Requests', 'Policy checks', 'Hosts', 'Data read', 'Run time', 'Failed', 'Missing', 'Partial', 'Drops', 'Revision'],
    rounds.map(({ measurement: m }, i) => {
      const t = m?.traffic;
      return [select(i), t?.Requests, t?.Policies, t?.Hosts, bytes(t), m?.seconds != null ? deadline(m.seconds) : null,
        ...['failed', 'missing', 'partial', 'drop'].map(key => m?.health[key] ?? (m?.health.ok != null ? 0 : null)),
        m?.revision?.slice(0, 7)];
    }));
  const repeats = rounds.map((r, i) => ({ ...r, i })).filter(r => r.retry);
  const retryRequests = repeats.reduce((total, r) => total + (r.retry.measurement?.traffic.Requests ?? 0), 0);
  const retries = repeats.length && element('section', 'box', element('h2', '', 'Separate retries'),
    line(retryRequests && plural(retryRequests, 'additional request') + ' measured',
      'The original scores, suggestions and refresh costs above stay unchanged.'),
    table('Same choices after a retry',
      ['Round', 'Calendar', 'Before', 'After', 'Gained', 'Lost', 'Ranked first', 'Requests', 'Data read', 'Run time', 'Revision'],
      repeats.map(({ retry, i, score }) => {
        const m = retry.measurement;
        return [select(i), retry.change, ratio(score), ratio(retry.score), retry.gained, retry.lost,
          retry.score.primaryFirst, m?.traffic.Requests, bytes(m?.traffic), m?.seconds != null ? deadline(m.seconds) : null,
          m?.revision?.slice(0, 7)];
      }), repeats.findIndex(r => r.i === current)),
    line('Gains and losses count exact choices separately. Changed choices have a retry label on the family plan.'));
  const requests = rounds.reduce((total, item) => total + (item.measurement?.traffic.Requests ?? 0), 0);
  const seconds = rounds.reduce((total, item) => total + item.timing.total, 0);
  const timed = rounds.reduce((total, item) => total + item.timing.timed, 0);
  const min = Math.min(...rounds.map(item => item.timing.minimum ?? Infinity));
  const first = rounds[0].before;
  const gains = first && 'The original snapshot returned ' + ratio(first) + ' first-round choices. This round returned ' +
    ratio(r.fixed) + ' on that same set.';
  const fees = element('section', 'box', element('h2', '', 'Shared calendar cost'),
    line(requests && plural(requests, 'request') + ' across measured refreshes',
      'The batch search runs locally after a refresh.'), costs,
    line('Counts include policy checks. An inequality marks incomplete byte measurements. Drops flag a sharp fall in listings. Separate retries are excluded.'));
  const timeNote = timed && plural(timed, 'timed family search') + ' · ' + (seconds / 3600).toFixed(1) +
    ' family-hours · Shortest ' + deadline(Math.floor(min)) + '.';
  const panels = r.timing.panels.map((p, i) => [
    'Group ' + (i + 1), p.size, p.first && day(p.first, zone()) + ' ' + time(p.first, zone()),
    p.through && day(p.through, zone()) + ' ' + time(p.through, zone()), p.seconds != null ? deadline(Math.floor(p.seconds)) : null,
    p.queries?.length,
  ]);
  const research = element('section', 'box', element('h2', '', 'Research time'), timeNote && element('p', '', timeNote),
    line('Each group compares opportunities for its families in parallel. Overlapping family-hours include shared research.'),
    table('Group windows for round ' + (current + 1) + ' · ' + zone(),
      ['Group', 'Families', 'Opened', 'Closed', 'Elapsed', 'Searches'], panels, -1));
  const evidence = element('section', 'box', element('div', 'between',
    element('h2', '', r.change || 'Session comparison'), tag('Round ' + (current + 1))),
    r.note && element('p', '', r.note), gains && element('p', '', gains), quality,
    line('¹ First-set choices already started by search time stay in the denominator.'),
    line('² The preceding snapshot is scored against the current round’s choices. The first set stays fixed across all rounds.'),
    ranks, line('Select a count to see those families. Each family appears once per round. The shortlist shows the first three distinct titles. Only the first three columns of counts are exact matches.'),
    disclosure('How to read the results',
      element('p', '', 'An exact match requires the same family, title, venue, start and any known end. Times use the same instant. Text comparison ignores case, Unicode composition and whitespace.'),
      element('p', '', 'The distinct column counts each requested session once if any family that requested it found it. ' +
        s.uniqueForEveryFamily + ' of ' + s.unique + ' matched for every requesting family. ' +
        plural(s.uniqueWithoutEnd, 'distinct session') + ' had no end time to compare.'),
      element('p', '', 'An original branch match also requires the same publisher URL and unmodified venue field. ' +
        s.publisher.originalOnly + ' additional choices met this rule, giving ' + s.publisher.confirmed + ' of ' + s.expected +
        ' including exact matches. ' + plural(s.organizerOnly, 'additional organizer link') + ' agreed on time and venue. Both categories stay outside the exact score.'),
      element('p', '', 'Ranking compares the first reference to the leading automatic suggestion and to the first three distinct titles. Coverage counts any eligible rank.')));
  if (s.calendar) {
    evidence.append(element('h3', '', 'Before household filters'),
      line(s.calendar.confirmed + ' of ' + plural(s.expected, 'choice') + ' appeared in the local calendar, including ' +
        plural(s.calendar.originalOnly, 'match', 'matches') + ' using the publisher’s original venue name.'),
      line(plural(s.calendar.filtered, 'choice') + ' appeared only before family filtering. ' +
        'These entries receive no credit in the household results.'));
    if (s.calendar.pendingAudience) evidence.append(line(
      'Published times matched ' + plural(s.calendar.pendingAudience, 'other choice') +
      '. Missing age guidance kept these out of the calendar and family scores.'));
  }
  if (r.rows[0]?.backup) {
    const alternatives = r.rows.filter(row => row.backup?.event);
    const earlier = r.rows.filter(row => row.backup?.earlier);
    evidence.append(element('h3', '', 'Changes at departure'),
      line(alternatives.length + ' of ' + plural(r.rows.length, 'family', 'families') + ' had a different venue with at least ' +
        plural(r.rows[0].backup.delay, 'minute') + ' to change plans from home.'),
      line('This check uses the first automatic suggestion and a recently rechecked schedule. ' +
        'It does not confirm space or change the ranking or exact score.'));
    if (earlier.length) evidence.append(line(plural(earlier.length, 'other family', 'other families') +
      ' could keep the first suggestion in reserve by planning a different outing on an earlier day.'));
  }
  byId('analysis').replaceChildren(...[evidence, fees, retries, research].filter(Boolean));
}

function setRound(index) {
  current = index;
  heading();
  if (analysis) results();
  else list();
}

function clear() {
  query.value = '';
  filter.value = 'all';
  list();
  query.focus();
}

if (sources?.length) {
  const entries = sources.map(c => element('li', '', link(c.address, c.label), c.summary && ' ' + c.summary));
  byId('map-credit').after(disclosure('Sources and credits', element('ul', '', ...entries)));
}
byId('print').onclick = () => window.print();
byId('clear').onclick = clear;
byId('earlier').onclick = () => setRound(current - 1);
byId('later').onclick = () => setRound(current + 1);
byId('plans').onclick = () => { analysis = false; setRound(current); };
byId('results').onclick = () => { analysis = true; setRound(current); };
choices.onchange = () => setRound(Number(choices.value));
query.oninput = list;
filter.onchange = list;
setRound(current);
