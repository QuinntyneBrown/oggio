import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import type { CollectionDraftView } from '@oggio/api';
import { firstValueFrom } from 'rxjs';

export interface CollectionRow {
  id: string;
  /** The address families use now. A changed address applies once it is published. */
  slug: string;
  name: string;
  tagline: string;
  status: 'published' | 'scheduled' | 'draft';
  goesLiveAt: string | null;
  hero: { src: string; focus: 'top' | 'middle' | 'bottom' } | null;
  /** The events its page would show now. */
  events: number;
  mode: 'rule' | 'picked';
  /** Null while its emails are off or cannot go out. */
  subscribers: number | null;
  editedAt: string;
  editedBy: string;
}

/** The picture at the top of the page, its words and the edge every crop keeps (L2-327). */
export interface HeroImage {
  photoId: string;
  alt: string;
  focus: 'top' | 'middle' | 'bottom';
}
export type HeroChoice = Pick<HeroImage, 'photoId' | 'alt'> & {
  /** Made with Nano Banana, here or by og (L2-365 criterion 5). */
  generated?: boolean;
};
/** What the editor changes so far (L2-326, L2-327). */
export interface CollectionWords {
  name: string;
  tagline: string;
  intro: string;
  slug: string;
  hero: HeroImage | null;
}
/** An event as the editor lists it (L2-328 criterion 7). */
export interface CollectionEvent {
  id: string;
  title: string;
  /** "Sat 13 Jun" */
  day: string;
  venue: string;
  activity: string;
  photo: string;
}
/** What a rule, or the query of a carousel, chooses now (L2-328 criteria 7 and 8). */
export interface RuleMatch {
  count: number;
  /** The first hundred, enough to start a hand-picked list from. */
  events: CollectionEvent[];
  /** How many more match but have no described picture. */
  noPicture: number;
}
/** One block of the page under the hero. Each kind uses its own members (L2-329). */
export interface CollectionSection {
  kind: 'carousel' | 'text' | 'featured' | 'signup';
  title: string;
  /** A carousel's events: `self`, another collection's ID or `query`. */
  source: string;
  /** The events of a `query`, in the language of a rule. */
  query: string;
  limit: number;
  heading: string;
  text: string;
  eventId: string;
  why: string;
}
/** A collection a carousel can show. */
export interface CollectionChoice {
  id: string;
  name: string;
  /** How many events families would see. */
  events: number;
  /** The pictures of the first five. */
  photos: string[];
}
/** What the Email updates tab changes (L2-339). The headline and intro are for the next email only. */
export interface CollectionEmails {
  on: boolean;
  every: 'added' | 'weekly' | 'monthly';
  headline: string;
  intro: string;
}
/** What stands beside them: counts and times, never an address. */
export interface EmailSummary {
  subscribers: number;
  /** Since Monday. */
  thisWeek: number;
  lastSent: string | null;
  /** The next time of each of these. */
  weekly: string;
  monthly: string;
  /** How many events would go now, and the first six. */
  new: number;
  events: CollectionEvent[];
}
export interface CollectionDetail {
  row: CollectionRow;
  draft: CollectionWords;
  /** The draft's events that families could see now, in order. A rule's are the first hundred. */
  events: CollectionEvent[];
  /** The rule, or the one last used while the events are hand-picked. */
  rule: string;
  noPicture: number;
  sections: CollectionSection[];
  /** The featured events that families could see now. */
  featured: CollectionEvent[];
  /** The other published and scheduled collections. */
  others: CollectionChoice[];
  emails: CollectionEmails;
  /** The restaurants in order, with whether families can see each one (L2-383). */
  restaurants?: CollectionRestaurant[];
  /** False until the server can send emails. Until then no signup box shows. */
  emailsReady: boolean;
  /** A published collection has saved changes that families don’t see yet. */
  unpublished: boolean;
  /** Goes up with each save. A save must carry the one it was made from. */
  version: number;
  /** Newest first. The summary follows the name: "created it". */
  history: { summary: string; actor: string; at: string }[];
}
/** A restaurant a collection holds. Only a published one shows on the page (L2-383). */
export interface CollectionRestaurant {
  id: string;
  slug: string;
  name: string;
  cuisine: string;
  status: 'published' | 'draft' | 'closed' | 'removed';
}

export type CollectionSave = CollectionWords & {
  version: number;
  mode: CollectionRow['mode'];
  rule: string;
  eventIds: string[];
  restaurantIds: string[];
  sections: CollectionSection[];
  emails: CollectionEmails;
};

const root = '/api/admin/collections';
const headers = { 'X-Oggio-Admin': '1' };
/** Where Oggio Admin loads a photo from. Its host serves no public crops. */
export const photoSrc = (photoId: string) => '/api/admin/photos/' + encodeURIComponent(photoId);

@Service()
export class CollectionsApi {
  private readonly http = inject(HttpClient);
  /** The collection that leads the public Collections page, by slug (L2-384). */
  featured() {
    return firstValueFrom(
      this.http.get<{ slug: string | null; order: string[] }>(root + '/featured'),
    );
  }
  setFeatured(slug: string | null) {
    return firstValueFrom(
      this.http.put<{ slug: string | null }>(root + '/featured', { slug }, { headers }),
    );
  }
  /** The order of the others after the lead, as slugs (L2-384). */
  setOrder(slug: string | null, order: string[]) {
    return firstValueFrom(
      this.http.put<{ slug: string | null; order: string[] }>(
        root + '/featured',
        { slug, order },
        { headers },
      ),
    );
  }
  list() {
    return firstValueFrom(this.http.get<{ rows: CollectionRow[] }>(root));
  }
  get(id: string) {
    return firstValueFrom(this.http.get<CollectionDetail>(root + '/' + encodeURIComponent(id)));
  }
  /** The counts and the next email of the Email updates tab. */
  email(id: string) {
    return firstValueFrom(
      this.http.get<EmailSummary>(root + '/' + encodeURIComponent(id) + '/email'),
    );
  }
  /** Sends the next email of the saved draft to the signed-in admin only. */
  testEmail(id: string) {
    return firstValueFrom(
      this.http.post<void>(root + '/' + encodeURIComponent(id) + '/email/test', null, { headers }),
    );
  }
  /** The saved draft as families would see it. */
  preview(id: string) {
    return firstValueFrom(
      this.http.get<CollectionDraftView>(root + '/' + encodeURIComponent(id) + '/page'),
    );
  }
  save(id: string, details: CollectionSave) {
    return firstValueFrom(
      this.http.put<CollectionDetail>(root + '/' + encodeURIComponent(id), details, { headers }),
    );
  }
  /** Saves the draft and shows it to families, now or at a time such as "2026-06-15T07:00" in Toronto. */
  publish(id: string, details: CollectionSave, goesLiveAt: string | null = null) {
    return firstValueFrom(
      this.http.post<CollectionDetail>(
        root + '/' + encodeURIComponent(id) + '/publish',
        { ...details, goesLiveAt },
        { headers },
      ),
    );
  }
  /** Cancels a set time, or takes the page down. Both return the collection to a draft. */
  withdraw(id: string, action: 'unschedule' | 'unpublish', version: number) {
    return firstValueFrom(
      this.http.post<CollectionDetail>(
        root + '/' + encodeURIComponent(id) + '/' + action,
        { version },
        { headers },
      ),
    );
  }
  remove(id: string, version: number) {
    return firstValueFrom(
      this.http.delete<void>(root + '/' + encodeURIComponent(id), { headers, params: { version } }),
    );
  }
  heroes() {
    return firstValueFrom(this.http.get<HeroChoice[]>(root + '/heroes'));
  }
  uploadHero(file: File) {
    const data = new FormData();
    data.append('file', file);
    return firstValueFrom(this.http.post<HeroChoice>(root + '/heroes', data, { headers }));
  }
  /** A generated option becomes a hero upload (L2-365). */
  keepGenerated(imageId: string) {
    return firstValueFrom(
      this.http.post<HeroChoice>(root + '/heroes/generated', { imageId }, { headers }),
    );
  }
  /** Up to six events that can join, by title. Those in `except` are already in. */
  findEvents(q: string, except: string[]) {
    return firstValueFrom(
      this.http.post<CollectionEvent[]>(root + '/events/search', { q, except }, { headers }),
    );
  }
  /** The events a rule or a query chooses, before it is saved. */
  match(rule: string) {
    return firstValueFrom(this.http.post<RuleMatch>(root + '/events/match', { rule }, { headers }));
  }
  create(name: string) {
    return firstValueFrom(this.http.post<CollectionRow>(root, { name }, { headers }));
  }
}
