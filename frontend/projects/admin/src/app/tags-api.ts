import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import type { TagColour } from '@oggio/components';
import { firstValueFrom, type Observable } from 'rxjs';

export type TagKind = 'event' | 'restaurant' | 'film';

/**
 * A tag in use, how many items of each kind carry it (L2-392), its colour and meaning (L2-400), and who first added
 * it and when (L2-398).
 */
export interface TagInUse {
  tag: string;
  events: number;
  restaurants: number;
  films: number;
  total: number;
  colour?: TagColour;
  meaning?: string;
  addedBy?: string;
  addedAt?: string | null;
}

/** An event, a restaurant or a film that carries tags, as the Tags page lists it. */
export interface TaggedItem {
  kind: TagKind;
  id: string;
  title: string;
  line: string;
  tags: string[];
  picture: string | null;
}

const root = '/api/admin/tags';
const headers = { 'X-Oggio-Admin': '1' };

/** Staff's tags on events, restaurants and films. Only Oggio Admin reads or writes them. */
@Service()
export class TagsApi {
  private readonly http = inject(HttpClient);
  async inUse() {
    return (await firstValueFrom(this.http.get<{ tags: TagInUse[] }>(root))).tags;
  }
  async of(kind: TagKind, id: string) {
    return (await firstValueFrom(this.http.get<{ tags: string[] }>(`${root}/${kind}/${id}`))).tags;
  }
  /** Makes the item carry exactly these tags, and answers with them as stored. */
  async save(kind: TagKind, id: string, tags: readonly string[]) {
    return (
      await firstValueFrom(
        this.http.put<{ tags: string[] }>(`${root}/${kind}/${id}`, { tags }, { headers }),
      )
    ).tags;
  }
  /** Renames a tag on every item, or merges it into a tag in use, and answers with every tag in use (L2-399). */
  async rename(from: string, to: string) {
    return this.change(
      this.http.post<{ tags: TagInUse[] }>(`${root}/rename`, { from, to }, { headers }),
    );
  }
  /** Takes a tag off every item and forgets its colour and meaning (L2-399). */
  async remove(tag: string) {
    return this.change(
      this.http.post<{ tags: TagInUse[] }>(`${root}/delete`, { tag }, { headers }),
    );
  }
  /** Sets a tag's colour and meaning (L2-400). */
  async style(tag: string, colour: TagColour, meaning: string) {
    return this.change(
      this.http.put<{ tags: TagInUse[] }>(`${root}/styles`, { tag, colour, meaning }, { headers }),
    );
  }
  private async change(sent: Observable<{ tags: TagInUse[] }>) {
    return (await firstValueFrom(sent)).tags;
  }
  async items(must: readonly string[], not: readonly string[], match: 'all' | 'any') {
    const params = { tag: [...must], without: [...not], match };
    return (
      await firstValueFrom(this.http.get<{ items: TaggedItem[] }>(`${root}/items`, { params }))
    ).items;
  }
}
