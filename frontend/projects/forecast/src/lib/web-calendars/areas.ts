import type { Library } from './published-calendar';

export interface Area {
  libraries?: Library[];
  name: string;
  shows?: string;
  cities: string[];
  provinces: string[];
  calendars?: { label: string; url: string }[];
  zone: string;
  extra?: 'ottawa' | 'toronto' | 'edmonton' | 'calgary' | 'quebec';
}

const eastern = 'America/Toronto';
const pacific = 'America/Vancouver';
const atlantic = 'America/Moncton';

// Source address fields include postal codes and both languages. Use
// geographic areas explicitly since several provinces share a time zone.
const on = ['on', 'ontario'];
const qc = ['qc', 'quebec'];
const onQc = [...on, ...qc];
const bc = ['bc', 'british columbia', 'colombie britannique'];
const ab = ['ab', 'alberta'];
const nb = ['nb', 'new brunswick', 'nouveau brunswick'];
const pe = ['pe', 'pei', 'prince edward island', 'ile du prince edouard'];
const ns = ['ns', 'nova scotia', 'nouvelle ecosse'];
const sk = ['sk', 'saskatchewan'];
const nl = ['nl', 'newfoundland and labrador', 'terre neuve et labrador'];
const mb = ['mb', 'manitoba'];

// Only the visitor's explicit selection from this public directory can go to a publisher.
export const areas: Area[] = [
  {
    name: 'Greater Toronto',
    provinces: on,
    shows: 'toronto',
    libraries: ['brampton', 'oakville', 'ajax'],
    cities: [
      'Toronto',
      'Toronto ON',
      'Etobicoke',
      'North York',
      'Scarborough',
      'Mississauga',
      'Brampton',
      'Oakville',
      'Markham',
      'Vaughan',
      'Richmond Hill',
      'Pickering',
      'Ajax',
      'Whitby',
      'Oshawa',
    ],
    zone: eastern,
    extra: 'toronto',
    calendars: [
      { label: 'Mississauga Drop-In', url: 'https://mississaugadropin.com/' },
      { label: 'Mississauga Library', url: 'https://www.mississauga.ca/library/programs/' },
      {
        label: 'Visit Mississauga',
        url: 'https://www.visitmississauga.ca/events/category/family/month/',
      },
      {
        label: 'Brampton festivals and events',
        url: 'https://www.brampton.ca/EN/Arts-Culture-Tourism/Festivals-and-Events/Calendar/',
      },
      {
        label: 'Toronto festivals and events',
        url: 'https://www.toronto.ca/explore-enjoy/festivals-events/festivals-events-calendar/',
      },
    ],
  },
  {
    name: 'Hamilton & Burlington',
    provinces: on,
    libraries: ['hamilton', 'oakville'],
    calendars: [{ label: 'Burlington Public Library', url: 'https://attend.bpl.on.ca/events' }],
    cities: ['Burlington', 'Hamilton', 'Dundas', 'Ancaster', 'Oakville', 'Milton'],
    zone: eastern,
  },
  {
    name: 'Ottawa & Gatineau',
    provinces: onQc,
    shows: 'ottawa',
    cities: ['Ottawa', 'Gatineau', 'Orléans', 'Orleans', 'Kanata', 'Nepean', 'Chelsea', 'Aylmer'],
    zone: eastern,
    extra: 'ottawa',
  },
  {
    name: 'Montréal & Laval',
    provinces: qc,
    shows: 'montreal',
    extra: 'quebec',
    calendars: [{ label: 'Ville de Montréal', url: 'https://montreal.ca/calendrier' }],
    cities: [
      'Montréal',
      'Montreal',
      'Laval',
      'Longueuil',
      'Brossard',
      'Repentigny',
      'Saint-Lambert',
      'Terrebonne',
      'Dorval',
    ],
    zone: eastern,
  },
  {
    name: 'Vancouver & Lower Mainland',
    provinces: bc,
    cities: [
      'Vancouver',
      'Vancouver BC',
      'North Vancouver',
      'West Vancouver',
      'Richmond',
      'New Westminster',
      'Burnaby',
      'Coquitlam',
      'Surrey',
      'Abbotsford',
      'Chilliwack',
    ],
    zone: pacific,
  },
  {
    name: 'Calgary',
    provinces: ab,
    extra: 'calgary',
    cities: ['Calgary', 'Airdrie', 'Cochrane', 'Okotoks'],
    zone: 'America/Edmonton',
  },
  {
    name: 'Charlottetown',
    provinces: pe,
    cities: ['Charlottetown', 'Summerside'],
    zone: 'America/Halifax',
  },
  {
    name: 'Edmonton',
    provinces: ab,
    extra: 'edmonton',
    cities: ['Edmonton', 'St. Albert', 'Sherwood Park'],
    zone: 'America/Edmonton',
  },
  { name: 'Fredericton', provinces: nb, cities: ['Fredericton', 'Oromocto'], zone: atlantic },
  {
    name: 'Halifax & Dartmouth',
    provinces: ns,
    shows: 'halifax',
    cities: ['Halifax', 'Dartmouth', 'Bedford', 'Halifax Regional Municipality'],
    zone: 'America/Halifax',
  },
  { name: 'Kingston', provinces: on, cities: ['Kingston', 'Gananoque', 'Napanee'], zone: eastern },
  {
    name: 'Kitchener, Waterloo & Guelph',
    provinces: on,
    libraries: ['waterloo', 'cambridge'],
    cities: ['Kitchener', 'Waterloo', 'Cambridge', 'Guelph', 'Stratford', 'Elora'],
    zone: eastern,
  },
  {
    name: 'London & Middlesex',
    provinces: on,
    libraries: ['middlesex'],
    calendars: [
      { label: 'Tourism London', url: 'https://www.londontourism.ca/events' },
      { label: 'Lambton County Library', url: 'https://lclibrary.libnet.info/events' },
    ],
    cities: [
      'London',
      'London ON',
      'St. Thomas',
      'Ailsa Craig',
      'Delaware',
      'Dorchester',
      'Glencoe',
      'Ilderton',
      'Komoka',
      'Lucan',
      'Melbourne',
      'Mount Brydges',
      'Parkhill',
      'Strathroy',
      'Thorndale',
      'Wardsville',
    ],
    zone: eastern,
  },
  {
    name: 'Moncton & Dieppe',
    provinces: nb,
    cities: ['Moncton', 'Dieppe', 'Riverview', 'Sackville'],
    zone: atlantic,
  },
  {
    name: 'Niagara Region',
    provinces: on,
    cities: ['St. Catharines', 'Niagara Falls', 'Niagara-on-the-Lake', 'Welland', 'Grimsby'],
    zone: eastern,
  },
  {
    name: 'Okanagan',
    provinces: bc,
    calendars: [
      {
        label: 'City of Kelowna',
        url: 'https://www.kelowna.ca/our-community/news-events/city-calendar/',
      },
    ],
    cities: ['Kelowna', 'Penticton', 'Vernon', 'Armstrong', 'West Kelowna'],
    zone: pacific,
  },
  {
    name: 'Québec City',
    provinces: qc,
    shows: 'quebec',
    extra: 'quebec',
    cities: ['Québec', 'Quebec', 'Quebec City', 'Lévis', 'Levis', 'Sainte-Foy'],
    zone: eastern,
  },
  { name: 'Regina', provinces: sk, cities: ['Regina', 'Moose Jaw'], zone: 'America/Regina' },
  {
    name: 'Saint John',
    provinces: nb,
    cities: ['Saint John', 'Rothesay', 'Quispamsis'],
    zone: atlantic,
  },
  { name: 'Saskatoon', provinces: sk, cities: ['Saskatoon', 'Warman'], zone: 'America/Regina' },
  {
    name: 'Sherbrooke',
    provinces: qc,
    extra: 'quebec',
    cities: ['Sherbrooke', 'Magog', 'Lennoxville'],
    zone: eastern,
  },
  {
    name: 'St. John’s',
    provinces: nl,
    cities: ["St. John's", "St John's", 'Mount Pearl'],
    zone: 'America/St_Johns',
  },
  {
    name: 'Trois-Rivières & Shawinigan',
    provinces: qc,
    extra: 'quebec',
    cities: ['Trois-Rivières', 'Trois-Rivieres', 'Shawinigan'],
    zone: eastern,
  },
  {
    name: 'Vancouver Island',
    provinces: bc,
    cities: [
      'Victoria',
      'Saanich',
      'Nanaimo',
      'Duncan',
      'Sidney',
      'Courtenay',
      'Parksville',
      'Campbell River',
      'Qualicum Beach',
    ],
    zone: pacific,
  },
  {
    name: 'Winnipeg',
    provinces: mb,
    calendars: [{ label: 'Winnipeg events', url: 'https://staywinnipeg.ca/events.html' }],
    cities: ['Winnipeg', 'Saint-Boniface'],
    zone: 'America/Winnipeg',
  },
];
