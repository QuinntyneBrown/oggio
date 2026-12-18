import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Location, NgTemplateOutlet } from '@angular/common';
import {
  afterRenderEffect,
  Component,
  computed,
  DestroyRef,
  DOCUMENT,
  effect,
  ElementRef,
  inject,
  linkedSignal,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';
import {
  eventAddress,
  eventDay,
  eventDayShort,
  eventIdOf,
  eventPrice,
  eventTime,
  eventWhen,
  ACCOUNTS,
  FAMILY,
  PersonalisationClient,
  type EventFacts,
  type EventFit,
  type SimilarEvents as SimilarAnswer,
} from '@oggio/api';
import {
  ActionBar,
  Avatar,
  BrandMark,
  Button,
  Destination,
  FactList,
  Icon,
  Link,
  NotInterestedButton,
  PhotoGallery,
  ScoreBadge,
  scoreVerdict,
  ShareSheet,
  SimilarEvents,
  Skeleton,
  SkipLink,
  StatusBanner,
  Toast,
  type Fact,
  type IconName,
} from '@oggio/components';
import { EatNearby } from './eat-nearby';
import { EventFoot } from './event-foot';
import { EventPanels } from './event-panels';
import { EventSections } from './event-sections';

const ways = [
  { key: 'car', label: 'By car', icon: 'car' },
  { key: 'transit', label: 'By transit', icon: 'bus' },
  { key: 'bike', label: 'By bike', icon: 'bike' },
  { key: 'walk', label: 'On foot', icon: 'walk' },
] as const satisfies readonly { key: string; label: string; icon: IconName }[];

/** "Checked this morning", "Checked today", "Checked yesterday" or "Checked 10 June". */
function checked(at: string, now: number) {
  // Both days are read in the event's own zone, which the answer's offset carries.
  const offset = /([+-])(\d\d):(\d\d)$/.exec(at);
  const shift = offset ? (offset[1] === '-' ? -1 : 1) * (+offset[2] * 60 + +offset[3]) * 60000 : 0;
  const today = new Date(now + shift).toISOString().slice(0, 10);
  const yesterday = new Date(now + shift - 86400000).toISOString().slice(0, 10);
  const day = at.slice(0, 10);
  if (day === today)
    return Number(at.slice(11, 13)) < 12 ? 'Checked this morning' : 'Checked today';
  if (day === yesterday) return 'Checked yesterday';
  return 'Checked ' + eventDay(at).split(' ').slice(1).join(' ');
}

/** An event's public page (L2-293 to L2-302). Anyone may open it. A household also sees why it fits. */
@Component({
  selector: 'og-event',
  host: { class: 'og-ui' },
  imports: [
    ActionBar,
    Avatar,
    BrandMark,
    Button,
    Destination,
    EatNearby,
    EventFoot,
    EventPanels,
    EventSections,
    FactList,
    Icon,
    Link,
    NgTemplateOutlet,
    NotInterestedButton,
    PhotoGallery,
    ScoreBadge,
    ShareSheet,
    SimilarEvents,
    Skeleton,
    SkipLink,
    StatusBanner,
    Toast,
  ],
  styleUrl: './event.scss',
  templateUrl: './event.html',
})
export class EventPage {
  private readonly router = inject(Router);
  private readonly location = inject(Location);
  private readonly view = inject(DOCUMENT).defaultView!;
  private readonly slug = toSignal(
    inject(ActivatedRoute).paramMap.pipe(map((params) => params.get('slug') ?? '')),
    { requireSync: true },
  );
  /** Only the ID finds the event. The words are for people (L2-293). */
  private readonly from = toSignal(
    inject(ActivatedRoute).queryParamMap.pipe(map((q) => q.get('from'))),
  );
  protected readonly sender = httpResource<{ name: string } | null>(() => {
    const token = this.from();
    return token
      ? '/api/event-pages/' +
          encodeURIComponent(this.slug()) +
          '/sender?token=' +
          encodeURIComponent(token)
      : undefined;
  });
  protected readonly id = computed(() => eventIdOf(this.slug()));
  protected readonly source = httpResource<EventFacts>(() => {
    const id = this.id();
    return id ? { url: '/api/events/' + id, credentials: 'omit' } : undefined;
  });
  protected readonly event = computed(() =>
    this.source.hasValue() ? this.source.value() : undefined,
  );
  /** An unknown, malformed or expired address. The server does not say which (L2-298). */
  protected readonly missing = computed(() => {
    const error = this.source.error();
    return !this.id() || (error instanceof HttpErrorResponse && error.status === 404);
  });
  protected readonly failed = computed(() => !this.missing() && !!this.source.error());
  /** A household that finished setup sees the family shell around the page (L2-296). */
  private readonly family = inject(FAMILY);
  protected readonly member = computed(() => this.family.state()?.next === null);
  /** The household's own reason and travel time. Never part of the public answer. */
  private readonly fitSource = httpResource<EventFit | null>(() => {
    const event = this.event();
    return event && this.member() ? '/api/events/' + event.id + '/fit' : undefined;
  });
  /**
   * A signed-in household's own view of the event (L2-309, L2-311): whether it hid the event.
   * A visitor never asks for it (L2-315).
   */
  private readonly account = inject(ACCOUNTS).account;
  private readonly personalisation = inject(PersonalisationClient);
  protected readonly personal = this.personalisation.event(() =>
    this.account() && this.member() && this.event() ? (this.id() ?? undefined) : undefined,
  );
  protected readonly own = computed(() =>
    this.personal.hasValue() && !this.personal.error() ? this.personal.value() : undefined,
  );
  protected readonly restoring = signal(false);
  protected readonly restoreFailed = signal(false);
  protected async bringBack(id: string) {
    this.restoring.set(true);
    this.restoreFailed.set(false);
    try {
      await this.personalisation.bringBack(id);
    } catch {
      this.restoreFailed.set(true);
    } finally {
      this.restoring.set(false);
    }
  }
  /** Anything but a reason leaves the panel out: the event does not fit, or the call failed. */
  protected readonly fit = computed(() => {
    if (this.fitSource.error() || !this.fitSource.hasValue()) return undefined;
    const fit = this.fitSource.value();
    return fit?.reason ? fit : undefined;
  });

  /** MD and wider: the main action sits under the facts and there is no bottom bar (L2-295). */
  protected readonly wide = signal(false);
  protected readonly sharing = signal(false);
  protected readonly copied = signal(false);
  /** Opened from a page of this app, so Back returns there. Opened directly, it leads to Today. */
  private readonly cameFromApp = !!this.router.lastSuccessfulNavigation();
  private readonly now = Date.now();
  private readonly heading = viewChild<ElementRef<HTMLHeadingElement>>('heading');

  protected readonly facts = computed<Fact[]>(() => {
    const event = this.event();
    if (!event) return [];
    const details = event.details;
    const range = event.ages;
    const ages =
      details?.ages ??
      (range ? `Ages ${range.min}${range.max >= 99 ? '+' : '–' + range.max}` : undefined);
    return [
      { term: 'When', icon: 'clock', value: eventWhen(event.start, event.end) },
      { term: 'Where', icon: 'map-pin', value: event.venue ?? '', note: details?.address },
      ...(ages ? [{ term: 'Ages', icon: 'users', value: ages } as const] : []),
      { term: 'Price', icon: 'ticket', value: eventPrice(event.price), note: details?.priceNote },
    ];
  });
  protected readonly kicker = computed(() =>
    [this.event()?.category, this.event()?.area].filter(Boolean).join(' · '),
  );
  protected readonly verdict = computed(() => scoreVerdict(this.event()?.score?.number ?? null));
  protected readonly checked = computed(() => {
    const at = this.event()?.checkedAt;
    return at ? checked(at, this.now) : '';
  });
  /** What the banner says, and the words that replace the main action (L2-298). */
  protected readonly state = computed(() => {
    const event = this.event();
    const next = event?.otherDates?.[0];
    const date = next ? `${eventDay(next.start)} · ${eventTime(next.start)}` : '';
    const again = date ? `It runs again ${date}.` : 'No new date yet.';
    switch (event?.status) {
      case 'sold-out':
        return {
          tone: 'sold',
          heading: 'Sold out for this date.',
          next: date ? `Next date with places: ${date}.` : '',
          off: 'Sold out',
        } as const;
      case 'cancelled':
        return {
          tone: 'cancelled',
          heading: 'Cancelled by the organiser.',
          next: again,
          off: 'No longer running',
        } as const;
      case 'past':
        return {
          tone: 'past',
          heading: 'This one has finished.',
          next: again,
          off: 'No longer running',
        } as const;
      default:
        return undefined;
    }
  });
  protected readonly muted = computed(() =>
    ['cancelled', 'past'].includes(this.state()?.tone ?? ''),
  );
  /** "Book" when the event has a price, "See it" when it is free or the price is unknown. */
  protected readonly actionLabel = computed(() =>
    this.event()?.price ? 'Book on the organiser’s site' : 'See it on the organiser’s site',
  );
  /** With no listing and nothing to say in its place, there is no main action and no bar. */
  protected readonly hasAction = computed(() => !!(this.event()?.url || this.state()));
  protected readonly calendar = computed(() => `/api/events/${this.event()?.id}/calendar.ics`);
  protected readonly maps = computed(() => {
    const at = this.event()?.position;
    return at
      ? `https://www.google.com/maps/dir/?api=1&destination=${at.latitude},${at.longitude}`
      : '';
  });
  protected readonly ways = computed(() => {
    const notes = this.event()?.details?.gettingThere;
    const fit = this.fit();
    return ways.flatMap((way) => {
      const text = notes?.[way.key];
      // The household's own travel time leads the note for its way of travelling.
      const minutes = fit && fit.mode === way.key ? `${fit.minutes} min` : '';
      return text ? [{ ...way, text, minutes }] : [];
    });
  });
  protected readonly dates = computed(() =>
    (this.event()?.otherDates ?? []).slice(0, 6).map((date) => ({
      href: '/e/' + date.slug,
      label: `${eventDay(date.start)} · ${eventTime(date.start)}`,
    })),
  );
  private readonly eventId = computed(() => this.event()?.id);
  /** Asked for once the event shows, so the page never waits for it. A visitor sends no cookie (L2-322). */
  private readonly similarSource = httpResource<SimilarAnswer>(() => {
    const id = this.eventId();
    return id
      ? {
          url: `/api/events/${id}/recommendations`,
          credentials: this.member() ? 'same-origin' : 'omit',
        }
      : undefined;
  });
  /** The last answer for this event. It stays in use while a newer one loads, and goes with the event. */
  private readonly answer = linkedSignal<
    { id?: string; items?: SimilarAnswer['items'] },
    SimilarAnswer['items'] | undefined
  >({
    source: () => {
      const value = this.similarSource.hasValue() ? this.similarSource.value() : undefined;
      const id = this.eventId();
      return { id, items: value?.eventId === id ? value?.items : undefined };
    },
    computation: ({ id, items }, before) =>
      items ?? (before?.source.id === id ? before?.value : undefined),
  });
  /** What the household has hidden since the page opened, so a card goes before the next answer comes. */
  private readonly hidden = toSignal(
    this.personalisation.updates.pipe(map((view) => view?.hidden ?? [])),
    { initialValue: [] },
  );
  protected readonly similarFailed = computed(
    () => !this.answer() && !!this.similarSource.error() && !this.similarSource.isLoading(),
  );
  protected readonly similarLoading = computed(() => !this.answer() && !this.similarFailed());
  protected readonly similar = computed(() =>
    (this.answer() ?? [])
      .filter(({ event }) => !this.hidden().some((hidden) => hidden.id.startsWith(event.id)))
      .map(({ event, reason }) => ({
        id: event.id,
        href: '/e/' + event.slug,
        title: event.title,
        reason,
        when: [eventDayShort(event.start), event.place].filter(Boolean).join(' · '),
        cost: [
          eventPrice(event.price, false),
          event.ages &&
            `ages ${event.ages.min}${event.ages.max >= 99 ? '+' : '–' + event.ages.max}`,
        ]
          .filter(Boolean)
          .join(' · '),
        photo: event.photo,
      })),
  );
  protected readonly loadSimilar = () => this.similarSource.reload();
  /** The listing's host, so a family knows where the link goes. */
  protected readonly host = computed(() => {
    const url = this.event()?.url;
    return (url && URL.parse(url)?.hostname.replace(/^www\./, '')) || '';
  });
  protected readonly organiser = computed(() => this.event()?.details?.organiser || this.host());
  protected readonly address = computed(() => eventAddress(this.event()?.slug ?? ''));
  protected readonly shareLine = computed(() => {
    const event = this.event();
    return event
      ? [eventDay(event.start), event.venue, eventPrice(event.price)].filter(Boolean).join(' · ')
      : '';
  });
  protected readonly shareText = computed(() => {
    const event = this.event();
    return event ? `${event.title} · ${eventDay(event.start)}, ${eventTime(event.start)}` : '';
  });

  constructor() {
    const media = this.view.matchMedia('(min-width: 48rem)');
    const resized = () => this.wide.set(media.matches);
    resized();
    media.addEventListener('change', resized);
    inject(DestroyRef).onDestroy(() => media.removeEventListener('change', resized));

    // A hide, an Undo or a new choice can change the row. It is asked for again while the old one shows.
    let revision = this.personalisation.revision();
    effect(() => {
      const now = this.personalisation.revision();
      if (now === revision) return;
      revision = now;
      untracked(this.loadSimilar);
    });

    const title = inject(Title);
    effect(() => {
      const name = this.missing() ? 'We can’t find that event' : (this.event()?.title ?? 'Event');
      title.setTitle(name + ' · Oggio');
    });
    // An old or hand-shortened address still opens. The bar then shows the current one (L2-293).
    effect(() => {
      const event = this.event();
      if (event && event.id === this.id() && event.slug !== this.slug())
        void this.router.navigate(['/e', event.slug], { replaceUrl: true });
    });
    // A screen reader starts at the title of whatever the page turned out to be (L2-302).
    let shown = '';
    afterRenderEffect(() => {
      const heading = this.heading()?.nativeElement;
      const now = this.missing()
        ? 'missing'
        : this.failed()
          ? 'failed'
          : (this.event()?.id ?? 'loading');
      if (!heading || now === shown) return;
      shown = now;
      heading.focus({ preventScroll: true });
    });
  }

  protected back(event: MouseEvent) {
    if (event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey)
      return;
    event.preventDefault();
    if (this.cameFromApp) this.location.back();
    else void this.router.navigateByUrl('/today');
  }
}
