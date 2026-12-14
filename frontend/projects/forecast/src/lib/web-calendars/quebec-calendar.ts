import { addDays } from '../search/intent';
import type { SearchEvent } from '../search/event-index';
import { label, listing } from './calendar-facts';
import type { Provider } from './public-feeds';

// SIT Québec publishes an unquoted header and one quoted, semicolon-separated
// record per line. Reject unexpected quoting or column changes rather than
// treating a shifted date, address or website as a fact.
const required = [
  'NomEtablissement',
  'TypeEtablissement',
  'AdresseType',
  'PointDeService',
  'NumeroVoie',
  'Municipalite',
  'ProvinceEtat',
  'Pays',
  'SiteInternet',
  'PeriodeOuvertureDateDebut',
  'PeriodeOuvertureDateFin',
  'PeriodeOuvertureDatesEstimees',
  'ClientelesAdmises',
] as const;

function fields(line: string, count: number) {
  if (line.length > 16_384) throw new Error('Unexpected tourism record');
  const field = /"((?:[^"]|"")*)"(?=;|$)/y;
  const row: string[] = [];
  let offset = 0;
  while (offset <= line.length) {
    field.lastIndex = offset;
    const cell = field.exec(line);
    if (!cell || row.length >= count) throw new Error('Invalid tourism record');
    row.push(cell[1].replaceAll('""', '"').trim());
    offset = field.lastIndex + 1;
  }
  if (row.length !== count) throw new Error('Incomplete tourism record');
  return row;
}

function date(value: string) {
  const parts = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(value);
  if (!parts) return;
  const day = parts[3] + '-' + parts[2] + '-' + parts[1];
  return Number.isFinite(Date.parse(day)) && addDays(day, 0) === day ? day : undefined;
}

export const quebecCalendar: Provider = {
  name: 'SIT Québec',
  url: 'https://www.donneesquebec.ca/recherche/dataset/82b06c86-253a-4e77-a050-c022462e90eb/resource/633fea25-6c70-43f6-8db1-547103849080/download/sit-quebec-evenements.csv',
  accept: 'text/csv',
  parse(data, window) {
    if (typeof data !== 'string') throw new Error('Unexpected tourism feed');
    const [header, ...lines] = data.trim().split(/\r?\n/);
    const names = header.split(';');
    const keys = new Map(names.map((name, i) => [name, i]));
    if (
      !lines.length ||
      lines.length > 8000 ||
      keys.size !== names.length ||
      keys.size > 128 ||
      required.some((name) => !keys.has(name))
    )
      throw new Error('Invalid tourism feed');
    const events: SearchEvent[] = [];
    const until = addDays(window.first, window.days);
    for (const line of lines) {
      const row = fields(line, names.length);
      const value = (key: (typeof required)[number]) => row[keys.get(key)!];
      if (
        value('PeriodeOuvertureDatesEstimees') !== 'Non' ||
        value('Pays') !== 'CANADA' ||
        !['Québec', 'Quebec'].includes(value('ProvinceEtat')) ||
        value('AdresseType') !== "Lieu de l'événement"
      )
        continue;
      const start = date(value('PeriodeOuvertureDateDebut'));
      const last = date(value('PeriodeOuvertureDateFin'));
      const city = label(value('Municipalite'), 65);
      const venue = label(value('PointDeService') || value('NumeroVoie'), 150);
      if (
        !city ||
        !venue ||
        !start ||
        !last ||
        start < window.first ||
        start >= until ||
        last < start
      )
        continue;
      // The period only establishes an opening. Never infer a daily schedule
      // or an exact age band from the publisher's broad audience labels.
      const ages = value('ClientelesAdmises').split('|');
      const family = ages.includes('Enfants');
      const event = listing(
        {
          provider: 'SIT Québec',
          title: value('NomEtablissement'),
          category: value('TypeEtablissement'),
          venue: venue + ' · ' + city,
          url: value('SiteInternet'),
          start,
          dateOnly: true,
          family,
          audience: family
            ? 'Children welcome · check ages'
            : ages.includes('Adultes') && !ages.includes('Adolescents')
              ? 'Adults'
              : null,
        },
        window,
      );
      if (event) events.push({ ...event, city });
    }
    return { events };
  },
};
