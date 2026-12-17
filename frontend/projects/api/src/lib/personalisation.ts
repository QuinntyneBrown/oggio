import { rxResource } from '@angular/core/rxjs-interop';
import { HttpClient } from '@angular/common/http';
import { inject, Service, signal } from '@angular/core';
import { FamilyClient } from './family-client';
import { firstValueFrom, Subject } from 'rxjs';

export type Activity =
  | 'films'
  | 'nature'
  | 'animals'
  | 'arts'
  | 'books'
  | 'museums'
  | 'music'
  | 'theatre'
  | 'sport'
  | 'swimming'
  | 'festivals';
export type Level = 'love' | 'like' | 'neutral' | 'never';
export type TimeOfDay = 'morning' | 'afternoon' | 'evening';
export type NotInterestedReason = 'once' | 'activity' | 'far' | 'price' | 'age' | 'organiser';

export interface HiddenEvent {
  id: string;
  title: string;
  reason: NotInterestedReason;
  detail: string;
  at: string;
}

/** What a household can change on Personalisation (L2-305 to L2-308). */
export interface PersonalisationChoices {
  mode: 'mix' | 'only';
  level: Partial<Record<Activity, Level>>;
  only: Activity[];
  priceMax: number | null;
  timesOfDay: TimeOfDay[];
  setting: 'any' | 'indoor' | 'outdoor';
  discovery: 'familiar' | 'balanced' | 'adventurous';
  mutedOrganisers: string[];
  travel: number;
}

export interface Personalisation extends PersonalisationChoices {
  hidden: HiddenEvent[];
  canUndo: boolean;
  activities: { id: Activity; label: string }[];
}

interface EventCard {
  id: string;
  title: string;
  when: string;
  venue: string;
  price: string | null;
  image: string | null;
  url: string | null;
}

interface PersonalEvent {
  event: EventCard;
  hidden: boolean;
  related: EventCard[];
}

interface Preview {
  count: number;
  suggestions: { id: string | null; title: string; detail: string; image: string | null }[];
  excluded: { reason: string; count: number }[];
}

export interface ReasonChoice {
  id: NotInterestedReason;
  label: string;
  effect: string;
}

export interface NotInterestedReasons {
  title: string;
  venue: string;
  /** Null for a film, which has no showtime of its own. */
  start: string | null;
  imagePath: string | null;
  choices: ReasonChoice[];
}

/** One-line hints under each activity, as the design writes them. */
export const ACTIVITY_HINTS: Record<Activity, string> = {
  films: 'In cinemas',
  nature: 'Trails, ravines, wildlife',
  animals: 'Farms, zoos, feeding time',
  arts: 'Making things',
  books: 'Story times, libraries',
  museums: 'Exhibitions, fossil digs',
  music: 'Concerts, workshops',
  theatre: 'Plays, puppets, shows',
  sport: 'Tasters and open days',
  swimming: 'Pools, splash pads',
  festivals: 'Parades, fairs, markets',
};

/** The household's personalisation. Never cached: it is the household's own (L2-305, L2-315). */
@Service()
export class PersonalisationClient {
  private readonly http = inject(HttpClient);
  /** Goes up whenever a change could alter what is suggested, so open lists can ask again. */
  readonly revision = signal(0);
  private readonly family = inject(FamilyClient);

  // Share updates with a settings page that is already open, without retaining household data.
  private readonly edits = new Subject<Personalisation>();
  readonly updates = this.edits.asObservable();

  private changed(view: Personalisation) {
    if (view?.travel) this.family.updateTravel(view.travel);
    this.edits.next(view);
    this.revision.update((n) => n + 1);
    return view;
  }

  event(id: () => string | undefined) {
    return rxResource({
      params: () => {
        const key = id();
        return key ? { key, revision: this.revision() } : undefined;
      },
      stream: ({ params }) =>
        this.http.get<PersonalEvent>(
          '/api/personalisation/events/' + encodeURIComponent(params.key),
        ),
    });
  }

  preview() {
    return rxResource({
      params: () => this.revision(),
      stream: () => this.http.get<Preview>('/api/personalisation/preview'),
    });
  }

  read() {
    return firstValueFrom(this.http.get<Personalisation>('/api/personalisation'));
  }

  async save(choices: PersonalisationChoices) {
    const saved = await firstValueFrom(
      this.http.put<Personalisation>('/api/personalisation', choices),
    );
    return this.changed(saved);
  }

  reasons(eventId: string) {
    return firstValueFrom(
      this.http.get<NotInterestedReasons>(
        '/api/personalisation/reasons/' + encodeURIComponent(eventId),
      ),
    );
  }

  async notInterested(eventId: string, reason: NotInterestedReason) {
    const answer = await firstValueFrom(
      this.http.post<{ message: string; personalisation: Personalisation }>(
        '/api/personalisation/not-interested',
        { eventId, reason },
      ),
    );
    this.changed(answer.personalisation);
    return answer;
  }

  async undo() {
    const view = await firstValueFrom(
      this.http.post<Personalisation>('/api/personalisation/undo', null),
    );
    return this.changed(view);
  }

  async bringBack(eventId: string) {
    const view = await firstValueFrom(
      this.http.delete<Personalisation>(
        '/api/personalisation/hidden/' + encodeURIComponent(eventId),
      ),
    );
    return this.changed(view);
  }

  async startAgain() {
    const view = await firstValueFrom(this.http.delete<Personalisation>('/api/personalisation'));
    return this.changed(view);
  }
}
