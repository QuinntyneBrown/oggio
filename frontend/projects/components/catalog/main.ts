import { Component, signal } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import type { NotInterestedReasons, TodayCarousel } from '@oggio/api';
import { form, FormField as BindField } from '@angular/forms/signals';
import {
  Accordion,
  AddButton,
  Alert,
  AppearanceSwitch,
  AccountAvatar,
  AppShell,
  Avatar,
  Badge,
  BottomNavigation,
  BrandMark,
  ScoreBadge,
  EventScore,
  ScoreMark,
  ScoreReason,
  Breadcrumb,
  Button,
  Card,
  Checkbox,
  ChipGroup,
  ChipRow,
  Chip,
  type Choice,
  CollectionPage,
  type CollectionContent,
  type CollectionEvent,
  ComingUp,
  ConfidenceMeter,
  ContainerGridStack,
  DangerLink,
  DatePicker,
  DayList,
  DayPanel,
  DescriptionList,
  Dialog,
  Divider,
  EmptyState,
  ErrorPage,
  EventCarousel,
  Footer,
  FormField,
  FormLayout,
  InlineMessage,
  Link,
  List,
  LocationField,
  Menu,
  NextCard,
  FilmSummary,
  FilmCredits,
  OnboardingShell,
  Pagination,
  Panel,
  PickCard,
  PickStrip,
  PickSummary,
  PlanRow,
  TodayPlanRow,
  WeekGlance,
  ProgressBar,
  RadioGroup,
  RowLink,
  SegmentedControl,
  Select,
  SidebarNavigation,
  Skeleton,
  SkipLink,
  Slider,
  Spinner,
  StatusPill,
  Stepper,
  Switch,
  Table,
  Tabs,
  TextField,
  Textarea,
  Toast,
  Tooltip,
  TopBar,
  WelcomeScreen,
  Icon,
  ActionBar,
  FactList,
  PhotoGallery,
  ShareSheet,
  SimilarEvents,
  type SimilarEventCard,
  StatusBanner,
  type Fact,
  NOT_INTERESTED,
  NotInterestedButton,
  NotInterestedSheet,
  SETUP_ACTION,
  TagFilter,
  TagInput,
  TagList,
  type TagChoice,
  type TagCount,
  TAG_STYLES,
  type TagStyle,
} from '../src/public-api';
document.title = 'Oggio component catalog';
/** The catalog's one Not interested sheet, opened by either button. */
const catalogSheet = signal(false);

/** Stands in for the app's Privacy at the end of setup's header row. */
@Component({
  selector: 'og-catalog-privacy',
  imports: [Icon],
  template: `
    <button type="button" class="onboard__privacy" aria-label="Privacy">
      <og-icon name="shield" /><span class="onboard__word">Privacy</span>
    </button>
  `,
})
class CatalogPrivacy {}

@Component({
  selector: 'og-root',
  imports: [
    TagFilter,
    TagInput,
    TagList,
    Accordion,
    AddButton,
    Alert,
    AccountAvatar,
    AppShell,
    Avatar,
    Badge,
    BottomNavigation,
    BrandMark,
    ScoreBadge,
    EventScore,
    ScoreMark,
    ScoreReason,
    Breadcrumb,
    Button,
    Card,
    Checkbox,
    ChipGroup,
    ChipRow,
    Chip,
    CollectionPage,
    ComingUp,
    ConfidenceMeter,
    ContainerGridStack,
    DangerLink,
    DatePicker,
    DayList,
    DayPanel,
    DescriptionList,
    Dialog,
    Divider,
    EmptyState,
    ErrorPage,
    EventCarousel,
    Footer,
    FormField,
    FormLayout,
    InlineMessage,
    Link,
    List,
    LocationField,
    Menu,
    NextCard,
    FilmSummary,
    FilmCredits,
    OnboardingShell,
    Pagination,
    Panel,
    PickCard,
    PickStrip,
    PickSummary,
    PlanRow,
    TodayPlanRow,
    WeekGlance,
    ProgressBar,
    RadioGroup,
    RowLink,
    SegmentedControl,
    Select,
    SidebarNavigation,
    Skeleton,
    SkipLink,
    Slider,
    Spinner,
    StatusPill,
    Stepper,
    Switch,
    Table,
    Tabs,
    TextField,
    Textarea,
    Toast,
    NotInterestedButton,
    NotInterestedSheet,
    Tooltip,
    TopBar,
    WelcomeScreen,
    Icon,
    ActionBar,
    FactList,
    PhotoGallery,
    ShareSheet,
    SimilarEvents,
    StatusBanner,
    BindField,
    AppearanceSwitch,
  ],
  providers: [
    { provide: NOT_INTERESTED, useFactory: () => ({ open: () => catalogSheet.set(true) }) },
    { provide: SETUP_ACTION, useValue: CatalogPrivacy },
    // Colours chosen on Manage tags (L2-400). Sand needs no entry.
    {
      provide: TAG_STYLES,
      useValue: signal(
        new Map<string, TagStyle>([
          ['date night', { colour: 'rose', meaning: 'Good for parents on a night off.' }],
          ['18+', { colour: 'ink', meaning: 'Adults only.' }],
          ['rainy day', { colour: 'sky', meaning: 'Indoors, or mostly covered.' }],
          ['hidden gem', { colour: 'sun', meaning: '' }],
          ['toddler-friendly', { colour: 'leaf', meaning: '' }],
        ]),
      ),
    },
  ],
  templateUrl: './catalog.html',
  styleUrl: './catalog.scss',
})
class Catalog {
  readonly variants = [
    'primary',
    'accent',
    'secondary',
    'ghost',
    'link',
    'danger',
    'danger-quiet',
    'google',
    'tile',
  ] as const;
  reload(screen: string) {
    location.hash = screen;
    location.reload();
  }
  readonly screen = location.hash;
  readonly dialog = signal(false);
  readonly toast = signal(false);
  readonly sharing = signal(false);
  readonly music = signal(false);
  readonly tags = signal<string[]>(['Date Night', 'Hidden gem']);
  readonly tagsInUse: TagCount[] = [
    { tag: 'Rainy day', total: 4 },
    { tag: 'Date Night', total: 3 },
    { tag: '18+', total: 2 },
    { tag: 'Birthday-worthy', total: 1 },
    { tag: 'Expensive', total: 1 },
    { tag: 'Hidden gem', total: 1 },
    { tag: 'New and exciting', total: 1 },
    { tag: 'Toddler-friendly', total: 1 },
  ];
  readonly tagChoice = signal<TagChoice>({
    must: ['Date Night', '18+'],
    not: ['Expensive'],
    match: 'all',
  });
  readonly photos = [
    {
      src: '/images/charlie-brown-christmas.jpg',
      alt: 'A low table set with a picture book',
      illustration: true,
    },
    { src: '/images/charlie-brown-christmas.jpg?2', alt: 'A soft play corner with a slide' },
  ];
  readonly retried = signal(false);
  readonly similar: SimilarEventCard[] = Array.from({ length: 8 }, (_, i) => ({
    id: 'similar-' + i,
    href: '#similar-' + i,
    title: i ? 'Pyjama storytime ' + i : 'Saturday drop-in: build, paint and tell stories together',
    reason: 'Also at Rockcliffe Park branch',
    when: 'Wed 17 Jun · Ottawa',
    cost: 'Free · ages 2–6',
    photo: i % 2 ? '/images/charlie-brown-christmas.jpg' : undefined,
  }));
  /** A "From tags" carousel: events, films and places to eat in turn (L2-414). */
  readonly mixed: TodayCarousel = {
    slug: 'date-night',
    title: 'Date night',
    note: 'Films, dinner and a show',
    size: 'standard',
    count: 6,
    events: ['Jazz on the patio', 'Candlelight quartet', 'Comedy night'].map((title, i) => ({
      id: 'night-' + i,
      title,
      venue: 'Mooney’s Bay Beach',
      start: '2026-06-13T19:30:00-04:00',
      minutes: 12,
      mode: 'drive',
      price: i ? 25 : 0,
      imagePath: null,
      url: 'https://example.org/' + i,
      score: 80 + i,
    })),
    films: [
      {
        id: 101,
        title: 'Winter Lights',
        certificate: 'PG',
        runtime: 112,
        release: '2026-12-25',
        poster: '',
        genres: 'Family, Animation',
        overview: 'Two sisters light up their street.',
      },
    ],
    restaurants: [
      {
        slug: 'luigis-trattoria',
        name: 'Luigi’s Trattoria',
        cuisine: 'Italian',
        summary: 'Handmade pasta and a kids’ menu.',
        area: 'Little Italy',
        priceRange: 2,
        openNow: true,
      },
      {
        slug: 'bangkok-garden',
        name: 'Bangkok Garden',
        cuisine: 'Thai',
        summary: 'Curries and noodles.',
        area: 'Centretown',
        priceRange: 0,
        openNow: false,
      },
    ],
  };
  readonly mixedWide: TodayCarousel = {
    ...this.mixed,
    slug: 'out-tonight',
    title: 'Out tonight',
    size: 'wide',
    films: [{ ...this.mixed.films![0], id: 102, title: 'The Long Night', release: '2026-06-01' }],
  };
  private readonly outings: CollectionEvent[] = Array.from({ length: 8 }, (_, i) => ({
    id: 'outing-' + i,
    href: '#outing-' + i,
    title: i ? 'Splash pad party ' + i : 'Paddle a canoe: a first try for the whole family',
    when: 'Sat 13 Jun · 3:30 PM',
    venue: 'Mooney’s Bay Beach',
    where: 'Mooney’s Bay Beach · $10 · Ages 6+',
    name: `Outing ${i}, Saturday 13 June, 3:30 PM, Mooney’s Bay Beach, $10, Ages 6+`,
    photo: i % 2 ? '/images/charlie-brown-christmas.jpg' : undefined,
    listing: i % 3 ? 'https://example.org/' + i : undefined,
  }));
  readonly collection: CollectionContent = {
    name: 'Summer by the Water',
    tagline: 'Beaches, splash pads and paddling around Ottawa',
    intro: ['Ottawa is a river city, and summer is when it shows.'],
    count: 8,
    address: 'oggio.ca/c/summer-by-the-water',
    updated: '13 June',
    hero: {
      src: '/images/charlie-brown-christmas.jpg',
      srcset: '',
      alt: 'A brightly lit stage',
      focus: 'bottom',
      illustration: true,
    },
    sections: [
      { kind: 'featured', event: this.outings[0], why: 'Calm water and patient instructors.' },
      { kind: 'carousel', title: 'Everything in this collection', events: this.outings },
      { kind: 'text', heading: 'Before you go', paragraphs: ['Pack sunscreen and water.'] },
      {
        kind: 'signup',
        heading: 'Get updates',
        text: 'We’ll email you when new events are added.',
        often: 'Every Thursday',
        inside: 'every Thursday',
      },
    ],
  };
  readonly facts: Fact[] = [
    { term: 'When', icon: 'clock', value: 'Sat 13 June · 11:00 AM – 11:45 AM' },
    { term: 'Where', icon: 'map-pin', value: 'Rockcliffe Park branch', note: '380 Springfield Rd' },
  ];
  readonly sheet = catalogSheet;
  readonly reasons: NotInterestedReasons = {
    title: 'Farm feeding time',
    venue: 'Riverdale Farm',
    start: '2026-07-11T14:00:00-04:00',
    imagePath: null,
    choices: [
      { id: 'once', label: 'Just not this one', effect: 'Hides this only' },
      {
        id: 'organiser',
        label: 'Not Riverdale Farm',
        effect: 'Mutes everything from Riverdale Farm',
      },
    ],
  };
  readonly interests = [
    { label: 'Art', value: 'art' },
    { label: 'Sports', value: 'sports' },
  ];
  readonly homes: Choice[] = [
    { value: 'solo', label: 'Just me', icon: 'user' },
    { value: 'family', label: 'Me, a partner and kids', icon: 'home' },
  ];
  readonly cars: Choice[] = [
    { value: '0', label: 'None', hint: 'Walk, bike or bus', icon: 'bike' },
    { value: '1', label: 'One', hint: 'One driver at a time', icon: 'car' },
    { value: '2', label: 'Two or more', hint: 'Can split up', icon: 'car-front' },
  ];
  readonly nav = [
    { label: 'Today', href: '#today', current: true, icon: 'home' },
    { label: 'Ahead', href: '#ahead', icon: 'calendar' },
    { label: 'Plans', href: '#plans', icon: 'repeat' },
    { label: 'Household', href: '#household', icon: 'users' },
  ] as const;
  readonly days = [
    { date: 'Sun 14', name: 'Tomorrow', pick: 'Storytime', confidence: 'verified' },
    { date: 'Mon 15', pick: 'Swimming', confidence: 'likely' },
    { date: 'Tue 16' },
  ] as const;
  readonly pick = {
    title: 'Animal tales',
    when: '10 AM',
    venue: 'Main Library',
    price: 'Free',
    minutes: 10,
    travel: 'walk',
    reason: 'Ada loves animals.',
    url: 'https://example.org',
    confidence: 'Verified',
    verifiedToday: true,
  };
  readonly details = form(signal({ name: 'Ada', subscription: false }));
}
bootstrapApplication(Catalog);
