import { HttpClient, HttpErrorResponse, HttpEventType, HttpResponse } from '@angular/common/http';
import { Service, inject, signal } from '@angular/core';
import { filter, firstValueFrom, tap } from 'rxjs';
import type { DetailsPage } from './details-model';
import type { Admin, AdminEvent, Catalogue, GeneratedOption, ScorePage, Session } from './models';

const root = '/api/admin';
const headers = { 'X-Oggio-Admin': '1' };
const scorePath = (event: string) => root + '/events/' + encodeURIComponent(event) + '/score';
const detailsPath = (event: string) => root + '/events/' + encodeURIComponent(event) + '/details';
const imagePath = (event: string, image: string) =>
  root + '/events/' + encodeURIComponent(event) + '/images/' + encodeURIComponent(image);

@Service()
export class AdminApi {
  private readonly http = inject(HttpClient);
  readonly session = signal<Session | null>(null);

  async identify() {
    const status = await firstValueFrom(this.http.get<Session>(root + '/session'));
    this.session.set(status);
    return status;
  }
  async signOut() {
    await firstValueFrom(this.http.post(root + '/sign-out', {}, { headers }));
    this.session.set(null);
  }
  events(params: Record<string, string> = {}) {
    return firstValueFrom(this.http.get<Catalogue>(root + '/events', { params }));
  }
  score(event: string) {
    return firstValueFrom(this.http.get<ScorePage>(scorePath(event)));
  }
  rescore(event: string) {
    return firstValueFrom(
      this.http.post<{ outcome: 'unchanged' | 'scored' | 'held'; page: ScorePage }>(
        scorePath(event) + '/rescore',
        {},
        { headers },
      ),
    );
  }
  override(event: string, decision: { number: number; reason: string; version: string }) {
    return firstValueFrom(
      this.http.put<ScorePage>(scorePath(event) + '/override', decision, { headers }),
    );
  }
  decide(event: string, decision: 'revert' | 'accept', version: string) {
    return firstValueFrom(
      this.http.post<ScorePage>(scorePath(event) + '/' + decision, { version }, { headers }),
    );
  }
  details(event: string) {
    return firstValueFrom(this.http.get<DetailsPage>(detailsPath(event)));
  }
  /** Replaces the set. A key sent as `null` is removed. A stale version is refused with 409. */
  saveDetails(event: string, version: string, details: Record<string, unknown>) {
    return firstValueFrom(
      this.http.put<DetailsPage>(detailsPath(event), { version, details }, { headers }),
    );
  }
  publish(eventId: string) {
    return firstValueFrom(this.http.put<Catalogue>(root + '/home', { eventId }, { headers }));
  }
  async upload(event: string, file: File, progress: (percent: number) => void) {
    const data = new FormData();
    data.append('file', file);
    const response = await firstValueFrom(
      this.http
        .post<AdminEvent>(root + '/events/' + encodeURIComponent(event) + '/images', data, {
          headers,
          observe: 'events',
          reportProgress: true,
        })
        .pipe(
          tap((e) => {
            if (e.type === HttpEventType.UploadProgress && e.total)
              progress(Math.min(99, Math.round((100 * e.loaded) / e.total)));
          }),
          filter((e): e is HttpResponse<AdminEvent> => e.type === HttpEventType.Response),
        ),
    );
    if (!response.body) throw new Error('Missing event');
    return response.body;
  }
  /**
   * Two pictures for a prompt, or one when the model made only one (L2-366 criterion 3). With a
   * `count` of 1 only one is asked for, where the page shows only one (L2-410).
   */
  async generate(kind: 'event' | 'hero', prompt: string, count?: 1 | 2) {
    const made = await firstValueFrom(
      this.http.post<{ options: GeneratedOption[] }>(
        root + '/generated-images',
        count ? { kind, prompt, count } : { kind, prompt },
        { headers },
      ),
    );
    return made.options;
  }
  /** One option made again from its picture and an instruction. */
  changeGenerated(id: string, instruction: string) {
    return firstValueFrom(
      this.http.post<GeneratedOption>(
        root + '/generated-images/' + encodeURIComponent(id) + '/change',
        { instruction },
        { headers },
      ),
    );
  }
  /** A generated draft joins an event's gallery. With `cover` it becomes the cover too (L2-410). */
  addGenerated(event: string, imageId: string, cover = false) {
    return firstValueFrom(
      this.http.post<AdminEvent>(
        root + '/events/' + encodeURIComponent(event) + '/images/generated',
        cover ? { imageId, cover } : { imageId },
        { headers },
      ),
    );
  }
  alt(event: string, image: string, alt: string) {
    return firstValueFrom(
      this.http.put<AdminEvent>(imagePath(event, image) + '/alt', { alt }, { headers }),
    );
  }
  cover(event: string, image: string) {
    return firstValueFrom(
      this.http.put<AdminEvent>(imagePath(event, image) + '/cover', {}, { headers }),
    );
  }
  remove(event: string, image: string) {
    return firstValueFrom(this.http.delete<AdminEvent>(imagePath(event, image), { headers }));
  }
  restore(event: string, image: string) {
    return firstValueFrom(
      this.http.post<AdminEvent>(imagePath(event, image) + '/restore', {}, { headers }),
    );
  }
  admins() {
    return firstValueFrom(this.http.get<Admin[]>(root + '/admins'));
  }
  invite(email: string, role: Admin['role']) {
    return firstValueFrom(this.http.post<Admin[]>(root + '/admins', { email, role }, { headers }));
  }
  resend(id: string) {
    return firstValueFrom(
      this.http.post<Admin[]>(
        root + '/admins/' + encodeURIComponent(id) + '/resend',
        {},
        { headers },
      ),
    );
  }
  revoke(id: string) {
    return firstValueFrom(
      this.http.delete<Admin[]>(root + '/admins/' + encodeURIComponent(id), { headers }),
    );
  }
}

export function failure(error: unknown) {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 403) return 'You don’t have permission to do that.';
    if (error.status === 413) return 'This image is too large. Choose a file up to 8 MB.';
    if ([400, 409, 422].includes(error.status) && typeof error.error?.detail === 'string')
      return error.error.detail as string;
  }
  return 'Couldn’t save your changes. Please try again.';
}

// Keep each form open on failure and suppress duplicate submissions.
export class Action {
  readonly busy = signal(false);
  readonly error = signal('');
  async run(save: () => Promise<void>) {
    if (this.busy()) return;
    this.error.set('');
    this.busy.set(true);
    try {
      await save();
    } catch (error) {
      this.error.set(failure(error));
    } finally {
      this.busy.set(false);
    }
  }
}
