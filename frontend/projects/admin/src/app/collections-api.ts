import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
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
  /** Null while its emails are off. */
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
export type HeroChoice = Pick<HeroImage, 'photoId' | 'alt'>;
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
export interface CollectionDetail {
  row: CollectionRow;
  draft: CollectionWords;
  /** The draft's events that families could see now, in order. */
  events: CollectionEvent[];
  /** Goes up with each save. A save must carry the one it was made from. */
  version: number;
  /** Newest first. The summary follows the name: "created it". */
  history: { summary: string; actor: string; at: string }[];
}
export type CollectionSave = CollectionWords & { version: number; eventIds: string[] };

const root = '/api/admin/collections';
const headers = { 'X-Oggio-Admin': '1' };
/** Where Oggio Admin loads a photo from. Its host serves no public crops. */
export const photoSrc = (photoId: string) => '/api/admin/photos/' + encodeURIComponent(photoId);

@Service()
export class CollectionsApi {
  private readonly http = inject(HttpClient);
  list() {
    return firstValueFrom(this.http.get<{ rows: CollectionRow[] }>(root));
  }
  get(id: string) {
    return firstValueFrom(this.http.get<CollectionDetail>(root + '/' + encodeURIComponent(id)));
  }
  save(id: string, details: CollectionSave) {
    return firstValueFrom(
      this.http.put<CollectionDetail>(root + '/' + encodeURIComponent(id), details, { headers }),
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
  /** Up to six events that can join, by title. Those in `except` are already in. */
  findEvents(q: string, except: string[]) {
    return firstValueFrom(
      this.http.post<CollectionEvent[]>(root + '/events/search', { q, except }, { headers }),
    );
  }
  create(name: string) {
    return firstValueFrom(this.http.post<CollectionRow>(root, { name }, { headers }));
  }
}
