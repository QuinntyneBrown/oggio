import { Service, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import type { Household } from './household';
import type { Family } from './family';
@Service()
export class FamilyClient implements Family {
  private readonly http = inject(HttpClient);
  private readonly current = signal<Household | undefined>(undefined);
  readonly state = this.current.asReadonly();
  async open() {
    const family =
      this.state() ?? (await firstValueFrom(this.http.post<Household>('/api/household', {})));
    this.current.set(family);
    return family;
  }
  async save(key: string, values: string[], returnToHousehold = false) {
    const family = await firstValueFrom(
      this.http.put<Household>('/api/steps/' + encodeURIComponent(key), values, {
        params: returnToHousehold ? { returnToHousehold } : {},
      }),
    );
    this.current.set(family);
    return family;
  }
  async erase() {
    await firstValueFrom(this.http.delete<void>('/api/household'));
    this.current.set(undefined);
    for (const key of Object.keys(sessionStorage))
      if (key.startsWith('draft.')) sessionStorage.removeItem(key);
  }
}
