import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** One restaurant as the Admin list shows it (L2-387). */
export interface RestaurantRow {
  id: string;
  slug: string;
  name: string;
  cuisine: string;
  area: string;
  priceRange: number | null;
  status: 'published' | 'draft' | 'closed';
  updatedAt: string;
}

const root = '/api/admin/restaurants';
const headers = { 'X-Oggio-Admin': '1' };

@Service()
export class RestaurantsApi {
  private readonly http = inject(HttpClient);
  list() {
    return firstValueFrom(this.http.get<{ restaurants: RestaurantRow[] }>(root));
  }
  publish(id: string) {
    return firstValueFrom(this.http.post<void>(`${root}/${id}/publish`, null, { headers }));
  }
  unpublish(id: string) {
    return firstValueFrom(this.http.post<void>(`${root}/${id}/unpublish`, null, { headers }));
  }
  close(id: string) {
    return firstValueFrom(this.http.post<void>(`${root}/${id}/close`, null, { headers }));
  }
  remove(id: string) {
    return firstValueFrom(this.http.delete<void>(`${root}/${id}`, { headers }));
  }
}
