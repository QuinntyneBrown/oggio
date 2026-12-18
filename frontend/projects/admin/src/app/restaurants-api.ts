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
  /** How many photos it has (L2-387). */
  photos?: number;
  /** The cover picture's address, when it has one (L2-387). */
  cover?: string | null;
  /** Staff's tags (L2-392). Admin only. */
  tags?: string[];
}

/** What the form changes. A save replaces the restaurant, so the parts the form does not show are sent back as they were (L2-374). */
export interface RestaurantDetails {
  name: string;
  slug?: string;
  cuisine: string;
  summary: string;
  description: string;
  address: string;
  latitude: number | null;
  longitude: number | null;
  area: string;
  timeZone: string;
  priceRange: number | null;
  website: string;
  phone: string;
  bookingLink: string;
  familyDetails: string[];
  dietaryOptions: string[];
  hours: { weekday: number; opens: string; closes: string }[];
}

/** One picture of a restaurant. The first is the cover; each needs words for people who cannot see it (L2-377). */
export interface RestaurantPhoto {
  id: string;
  src: string;
  alt: string;
  cover: boolean;
  generated: boolean;
}

export interface RestaurantRecord extends RestaurantDetails {
  id: string;
  status: RestaurantRow['status'];
  photos?: RestaurantPhoto[];
}

const root = '/api/admin/restaurants';
const headers = { 'X-Oggio-Admin': '1' };

@Service()
export class RestaurantsApi {
  private readonly http = inject(HttpClient);
  list() {
    return firstValueFrom(this.http.get<{ restaurants: RestaurantRow[] }>(root));
  }
  get(id: string) {
    return firstValueFrom(this.http.get<RestaurantRecord>(`${root}/${id}`));
  }
  create(details: RestaurantDetails) {
    return firstValueFrom(this.http.post<RestaurantRecord>(root, details, { headers }));
  }
  save(id: string, details: RestaurantDetails) {
    return firstValueFrom(this.http.put<RestaurantRecord>(`${root}/${id}`, details, { headers }));
  }
  addPhoto(id: string, file: File) {
    const data = new FormData();
    data.append('file', file);
    return firstValueFrom(
      this.http.post<RestaurantRecord>(`${root}/${id}/photos`, data, { headers }),
    );
  }
  /** A generated option joins the gallery, labelled Illustration to families (L2-377). */
  addGenerated(id: string, imageId: string) {
    return firstValueFrom(
      this.http.post<RestaurantRecord>(`${root}/${id}/photos/generated`, { imageId }, { headers }),
    );
  }
  changePhoto(id: string, photo: string, change: { alt?: string; cover?: boolean }) {
    return firstValueFrom(
      this.http.put<RestaurantRecord>(`${root}/${id}/photos/${photo}`, change, { headers }),
    );
  }
  removePhoto(id: string, photo: string) {
    return firstValueFrom(
      this.http.delete<RestaurantRecord>(`${root}/${id}/photos/${photo}`, { headers }),
    );
  }
  /** Another restaurant with this name at this address, if there is one (L2-388). */
  listed(name: string, address: string, except: string | null) {
    const params = new URLSearchParams({ name, address });
    if (except) params.set('except', except);
    return firstValueFrom(
      this.http.get<{ restaurant: RestaurantRow | null }>(`${root}/listed?${params}`),
    );
  }
  /** How many restaurants feeds show; 0 is off (L2-389). */
  feed() {
    return firstValueFrom(this.http.get<{ count: number; most: number }>(`${root}/feed`));
  }
  setFeed(count: number) {
    return firstValueFrom(
      this.http.put<{ count: number; most: number }>(`${root}/feed`, { count }, { headers }),
    );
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
