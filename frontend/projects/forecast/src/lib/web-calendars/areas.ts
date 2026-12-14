import type { Library } from './published-calendar';

export interface Area {
  libraries?: Library[];
  name: string;
  shows?: string;
  cities: string[];
  calendars?: { label: string; url: string }[];
  zone: string;
  extra?: 'ottawa' | 'toronto' | 'edmonton' | 'calgary' | 'quebec';
}

const eastern = 'America/Toronto';
const pacific = 'America/Vancouver';
const atlantic = 'America/Moncton';

// Only the visitor's explicit selection from this public directory can go to a publisher.
export const areas: Area[] = [
  {
    name: 'Greater Toronto',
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
    libraries: ['hamilton', 'oakville'],
    calendars: [{ label: 'Burlington Public Library', url: 'https://attend.bpl.on.ca/events' }],
    cities: ['Burlington', 'Hamilton', 'Dundas', 'Ancaster', 'Oakville', 'Milton'],
    zone: eastern,
  },
  {
    name: 'Ottawa & Gatineau',
    shows: 'ottawa',
    cities: ['Ottawa', 'Gatineau', 'Orléans', 'Orleans', 'Kanata', 'Nepean', 'Chelsea', 'Aylmer'],
    zone: eastern,
    extra: 'ottawa',
  },
  {
    name: 'Montréal & Laval',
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
    extra: 'calgary',
    cities: ['Calgary', 'Airdrie', 'Cochrane', 'Okotoks'],
    zone: 'America/Edmonton',
  },
  { name: 'Charlottetown', cities: ['Charlottetown', 'Summerside'], zone: 'America/Halifax' },
  {
    name: 'Edmonton',
    extra: 'edmonton',
    cities: ['Edmonton', 'St. Albert', 'Sherwood Park'],
    zone: 'America/Edmonton',
  },
  { name: 'Fredericton', cities: ['Fredericton', 'Oromocto'], zone: atlantic },
  {
    name: 'Halifax & Dartmouth',
    shows: 'halifax',
    cities: ['Halifax', 'Dartmouth', 'Bedford', 'Halifax Regional Municipality'],
    zone: 'America/Halifax',
  },
  { name: 'Kingston', cities: ['Kingston', 'Gananoque', 'Napanee'], zone: eastern },
  {
    name: 'Kitchener, Waterloo & Guelph',
    libraries: ['waterloo', 'cambridge'],
    cities: ['Kitchener', 'Waterloo', 'Cambridge', 'Guelph', 'Stratford', 'Elora'],
    zone: eastern,
  },
  {
    name: 'London & Middlesex',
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
    cities: ['Moncton', 'Dieppe', 'Riverview', 'Sackville'],
    zone: atlantic,
  },
  {
    name: 'Niagara Region',
    cities: ['St. Catharines', 'Niagara Falls', 'Niagara-on-the-Lake', 'Welland', 'Grimsby'],
    zone: eastern,
  },
  {
    name: 'Okanagan',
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
    shows: 'quebec',
    extra: 'quebec',
    cities: ['Québec', 'Quebec', 'Quebec City', 'Lévis', 'Levis', 'Sainte-Foy'],
    zone: eastern,
  },
  { name: 'Regina', cities: ['Regina', 'Moose Jaw'], zone: 'America/Regina' },
  { name: 'Saint John', cities: ['Saint John', 'Rothesay', 'Quispamsis'], zone: atlantic },
  { name: 'Saskatoon', cities: ['Saskatoon', 'Warman'], zone: 'America/Regina' },
  {
    name: 'Sherbrooke',
    extra: 'quebec',
    cities: ['Sherbrooke', 'Magog', 'Lennoxville'],
    zone: eastern,
  },
  {
    name: 'St. John’s',
    cities: ["St. John's", "St John's", 'Mount Pearl'],
    zone: 'America/St_Johns',
  },
  {
    name: 'Trois-Rivières & Shawinigan',
    extra: 'quebec',
    cities: ['Trois-Rivières', 'Trois-Rivieres', 'Shawinigan'],
    zone: eastern,
  },
  {
    name: 'Vancouver Island',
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
    calendars: [{ label: 'Winnipeg events', url: 'https://staywinnipeg.ca/events.html' }],
    cities: ['Winnipeg', 'Saint-Boniface'],
    zone: 'America/Winnipeg',
  },
];
