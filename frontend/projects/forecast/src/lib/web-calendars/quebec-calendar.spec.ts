// Unit Test: Quebec provincial calendar reader. A parser check with no implemented L2 behaviour of its own, so it carries no trace.
import { calendarWindow } from './calendar-facts';
import { CalendarClient } from './calendar-client';
import { quebecCalendar as calendar } from './quebec-calendar';

const now = Date.parse('2026-06-08T16:00:00Z');
const week = calendarWindow(now, 7, 'America/Toronto');
const record = {
  PeriodeOuvertureDateFin: '12/06/2026',
  NomEtablissement: 'Marché "local"; créateurs',
  TypeEtablissement: 'Festival',
  AdresseType: "Lieu de l'événement",
  PointDeService: 'Centre des arts',
  NumeroVoie: '300, rue du Parc',
  Municipalite: 'Montréal',
  ProvinceEtat: 'Québec',
  Pays: 'CANADA',
  SiteInternet: 'https://venue.example/festival',
  PeriodeOuvertureDateDebut: '09/06/2026',
  PeriodeOuvertureDatesEstimees: 'Non',
  ClientelesAdmises: 'Enfants|Adultes',
  Courriel: 'discard@example.org',
};
const header = Object.keys(record).join(';');
const csv = (...rows: Partial<typeof record>[]) =>
  [
    header,
    ...rows.map((row) =>
      Object.values({ ...record, ...row })
        .map((value) => '"' + value.replaceAll('"', '""') + '"')
        .join(';'),
    ),
  ].join('\r\n');
afterEach(() => vi.unstubAllGlobals());

it('reads confirmed openings, quoting and reordered columns without inventing times or retaining contact fields', () => {
  const { events } = calendar.parse(
    csv(
      {},
      { AdresseType: 'Exploitation' },
      { ProvinceEtat: 'Ontario' },
      { PeriodeOuvertureDateDebut: '15/06/2026' },
      { PeriodeOuvertureDatesEstimees: 'Oui' },
      { PeriodeOuvertureDateFin: '31/02/2026' },
      { PeriodeOuvertureDateFin: '08/06/2026' },
      { SiteInternet: 'http://venue.example' },
      { NomEtablissement: 'Spectacle', PointDeService: '', ClientelesAdmises: 'Adultes' },
    ),
    week,
  );
  expect(events).toHaveLength(2);
  expect(events[0]).toMatchObject({
    start: '2026-06-09',
    end: null,
    title: record.NomEtablissement,
    city: 'Montréal',
    venue: 'Centre des arts · Montréal',
    provider: 'SIT Québec',
    category: 'Festival',
    price: null,
    verifiedToday: false,
  });
  expect(events[1]).toMatchObject({
    audience: 'Adults · check age limits',
    venue: '300, rue du Parc · Montréal',
  });
  expect(JSON.stringify(events)).not.toContain(record.Courriel);
  for (const body of [
    null,
    {},
    '',
    header,
    csv({}).replace('Municipalite', 'BadColumn'),
    csv({}).slice(0, -1),
    csv({}) + ';"shifted"',
  ]) {
    expect(() => calendar.parse(body, week)).toThrow();
  }
});

it('reuses the provincial download across localities without mixing up results', async () => {
  vi.useFakeTimers();
  try {
    const fetch = vi.fn(async (url: string) =>
      url === calendar.url
        ? new Response(csv({}, { Municipalite: 'Sherbrooke' }), {
            headers: { 'content-type': 'text/csv; charset=utf-8' },
          })
        : Response.json({ results: { bindings: [] } }),
    );
    vi.stubGlobal('fetch', fetch);
    const client = new CalendarClient();
    const load = (place: string) =>
      client.load(place, 'music', 7, now, new AbortController().signal);
    const first = await load('Montréal & Laval');
    expect(first.events.map((event) => event.city)).toEqual(['Montréal']);
    const pending = load('Sherbrooke');
    await vi.advanceTimersByTimeAsync(11000);
    expect((await pending).events.map((event) => event.city)).toEqual(['Sherbrooke']);
    expect(fetch.mock.calls.filter(([url]) => url === calendar.url)).toHaveLength(1);
  } finally {
    vi.useRealTimers();
  }
});
