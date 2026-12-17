import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom, timeout, type Observable } from 'rxjs';
import { emailProblem } from './sharing';

const patience = 10_000;

/** What a confirmation link leads to. The name, address and cadence are absent when no published collection is there. */
export interface ConfirmState {
  state: 'waiting' | 'confirmed' | 'expired';
  name?: string | null;
  slug?: string | null;
  cadence?: string | null;
}

/** Signing up for a collection's emails (L2-335). The requests belong to an address, so they carry no cookie. */
@Injectable({ providedIn: 'root' })
export class CollectionClient {
  private readonly http = inject(HttpClient);

  /** The answer is the same for every address it takes. It says nothing about who signed up before. */
  async signUp(slug: string, email: string): Promise<'sent' | 'invalid' | 'failed'> {
    if (emailProblem(email)) return 'invalid';
    try {
      await firstValueFrom(
        this.http
          .post<void>(this.address(slug) + '/signups', { email }, { credentials: 'omit' })
          .pipe(timeout(patience)),
      );
      return 'sent';
    } catch (error) {
      return error instanceof HttpErrorResponse && error.status === 400 ? 'invalid' : 'failed';
    }
  }

  /** Changes nothing. */
  confirmDetails(slug: string, link: string) {
    return this.confirmation(
      this.http.get<ConfirmState>(this.link(slug, link), { credentials: 'omit' }),
    );
  }

  confirm(slug: string, link: string) {
    return this.confirmation(
      this.http.post<ConfirmState>(this.link(slug, link), null, { credentials: 'omit' }),
    );
  }

  private confirmation(call: Observable<ConfirmState>) {
    return firstValueFrom(call.pipe(timeout(patience)));
  }
  private address(slug: string) {
    return '/api/collections/' + encodeURIComponent(slug);
  }
  private link(slug: string, link: string) {
    return this.address(slug) + '/confirm?t=' + encodeURIComponent(link);
  }
}
