const data = JSON.parse(byId('study').textContent);
const family = byId('family');
const query = byId('query');
const dates = byId('date');
const travel = byId('travel');
const topics = byId('topics');
const order = byId('order');
const pageSize = 6;
const profile = () => data.families[family.selectedIndex];
const switches = [...byId('switches').querySelectorAll('input')];
let offset = 0;

function show(start = 0) {
  const row = profile();
  const interests = [...topics.querySelectorAll('input:checked')].map(x => x.value);
  const matches = selectOutings(row.options, {
    query: query.value, date: dates.value, minutes: travel.value === '' ? null : Number(travel.value), order: order.value, interests,
    ...Object.fromEntries(switches.map(x => [x.id, x.checked])),
  });
  offset = Math.min(start, Math.max(0, Math.floor((matches.length - 1) / pageSize) * pageSize));
  const visible = matches.slice(offset, offset + pageSize);
  const label = plural(matches.length, 'outing');
  byId('count').textContent = label;
  byId('note').textContent = bar([family.selectedOptions[0].text, 'Ranked among ' +
    plural(row.options.length, 'eligible outing'), row.mode === 'walk' && data.walkingMap?.notice]);
  byId('outings').replaceChildren(...visible.map(item => {
    const card = outing('Rank ' + item.rank, item, row, { zone: row.zone, asOf: data.asOf });
    card.firstChild.append(...item.interests.map(i => tag(i, interests.includes(i) ? 'good' : 'subtle')));
    return card;
  }));
  byId('empty').hidden = !!matches.length;
  byId('message').textContent = row.options.length ? 'No outings match these filters.' :
    'This search found no eligible outings for this family.';
  byId('reset').hidden = !row.options.length;
  byId('pages').hidden = matches.length <= pageSize;
  byId('back').disabled = !offset;
  byId('forward').disabled = offset + pageSize >= matches.length;
  byId('position').textContent = (offset + 1) + '–' + (offset + visible.length) + ' of ' + nf.format(matches.length);
  document.querySelector('.jump').textContent = 'Show ' + label + ' ↓';
  byId('clear').disabled = !interests.length && !query.value && !dates.value && !travel.value &&
    !switches.some(s => s.checked);
}

function changeFamily(index) {
  family.selectedIndex = index;
  const { options, zone, from, through } = profile();
  byId('earlier').disabled = index === 0;
  byId('later').disabled = index === data.families.length - 1;
  byId('stamp').textContent = 'Saved on ' + dated(data.asOf, zone, true) + ' at ' + time(data.asOf, zone);
  byId('scope').textContent = bar([localDate(from, from.slice(0, 4) !== through.slice(0, 4)) +
    ' – ' + localDate(through, true), zone]);
  dates.replaceChildren(new Option('All dates', ''));
  const days = new Map(options.map(o => [o.date, o.start]));
  for (const d of [...days.keys()].sort()) dates.add(new Option(day(days.get(d), zone), d));
  travel.replaceChildren(new Option('Any trip', ''));
  const lengths = new Set(options.map(o => o.trip?.travelMinutes ?? o.minutes));
  for (const m of [...lengths].sort((a, b) => a - b)) travel.add(new Option('≤ ' + m + ' min', m));
  for (const label of topics.querySelectorAll('label')) label.remove();
  const interests = [...new Set(options.flatMap(o => o.interests))];
  topics.hidden = !interests.length;
  for (const interest of interests) {
    const input = element('input');
    input.type = 'checkbox';
    input.value = interest;
    topics.append(element('label', '', input, interest));
  }
  order.value = 'rank';
  reset();
}

function reset() {
  query.value = dates.value = travel.value = '';
  for (const input of document.querySelectorAll('input[type=checkbox]')) input.checked = false;
  show();
}

function paginate(delta) {
  show(offset + delta * pageSize);
  byId('results').focus({ preventScroll: true });
  byId('results').scrollIntoView();
}

data.families.forEach(({ id, family: name }) => family.add(new Option(bar([id, name]), id)));
byId('timing').textContent = data.availability || '';
byId('map-credit').append(...[data.walkingMap?.attribution, link(data.walkingMap?.terms, 'Map data terms')].filter(Boolean));
footer(data.credits);
family.onchange = () => changeFamily(family.selectedIndex);
byId('earlier').onclick = () => changeFamily(family.selectedIndex - 1);
byId('later').onclick = () => changeFamily(family.selectedIndex + 1);
byId('clear').onclick = () => { reset(); query.focus(); };
byId('reset').onclick = () => { reset(); byId('results').focus(); };
byId('back').onclick = () => paginate(-1);
byId('forward').onclick = () => paginate(1);
document.querySelector('.tools').oninput = order.onchange = () => show();
// Re-evaluate elapsed departures when returning to a saved tab.
window.addEventListener('focus', () => { if (byId('upcoming').checked) show(offset); });
changeFamily(0);
