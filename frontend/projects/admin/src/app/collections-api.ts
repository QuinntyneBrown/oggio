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

const root = '/api/admin/collections';
const headers = { 'X-Oggio-Admin': '1' };

@Service()
export class CollectionsApi {
  private readonly http = inject(HttpClient);
  list() {
    return firstValueFrom(this.http.get<{ rows: CollectionRow[] }>(root));
  }
  get(id: string) {
    return firstValueFrom(this.http.get<CollectionRow>(root + '/' + encodeURIComponent(id)));
  }
  create(name: string) {
    return firstValueFrom(this.http.post<CollectionRow>(root, { name }, { headers }));
  }
}
