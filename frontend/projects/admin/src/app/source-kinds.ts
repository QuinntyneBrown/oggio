/** The four kinds of source an admin would name. Oggio reads 24 formats, most of them one website's. */
export const kinds = ['Web page', 'iCal feed', 'Open data', 'RSS feed', 'Removed source'] as const;
export type Kind = (typeof kinds)[number];

const named: Record<string, Kind> = {
  ical: 'iCal feed',
  'library-ical': 'iCal feed',
  rss: 'RSS feed',
  'local-news': 'RSS feed',
  'local-roundup': 'RSS feed',
  '613cal': 'Open data',
  artsdata: 'Open data',
  'shared-events': 'Open data',
  'toronto-drop-in': 'Open data',
  'toronto-library': 'Open data',
};

export function kindOf(format: string | null): Kind {
  return format ? (named[format] ?? 'Web page') : 'Removed source';
}
