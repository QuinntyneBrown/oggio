import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { firstValueFrom, takeUntil, type Observable } from 'rxjs';

export interface ImportOptions {
  /** Whether this person may publish imported events straight away. */
  live: boolean;
  fields: { name: string; type: string; required: boolean; note: string }[];
  example: string;
}

export interface ImportRun {
  id: string;
  status: 'Uploading' | 'Checked' | 'Cancelled';
  received: number;
  rows: number | null;
  /** Why no events could be read. The file is kept either way. */
  note: string | null;
}

export interface Reservation {
  requestId: string;
  fileName: string;
  length: number;
  destination: 'drafts' | 'live';
}

/** One upload by any admin. `by` is null once that person has lost access. */
export interface PastUpload {
  id: string;
  fileName: string;
  length: number;
  by: string | null;
  at: string;
  status: ImportRun['status'];
  rows: number | null;
}
export interface UploadPage {
  total: number;
  number: number;
  items: PastUpload[];
}

export const importsRoot = '/api/admin/jobs/imports';
/** The most one request may carry, so a file travels in parts. */
export const partBytes = 16 * 1024;
const headers = { 'X-Oggio-Admin': '1' };

@Service()
export class ImportsApi {
  private readonly http = inject(HttpClient);
  options() {
    return firstValueFrom(this.http.get<ImportOptions>(importsRoot + '/options'));
  }
  history(q: string, status: string, page: number) {
    const params = { q, status, page };
    return firstValueFrom(this.http.get<UploadPage>(importsRoot, { params }));
  }
  reserve(reservation: Reservation) {
    return firstValueFrom(this.http.post<ImportRun>(importsRoot, reservation, { headers }));
  }
  /** Unsubscribing on `stop` aborts the request. */
  part(id: string, start: number, bytes: Blob, stop: Observable<unknown>) {
    const url = `${importsRoot}/${id}/parts/${start}`;
    return firstValueFrom(this.http.put<ImportRun>(url, bytes, { headers }).pipe(takeUntil(stop)));
  }
  check(id: string, stop: Observable<unknown>) {
    const url = `${importsRoot}/${id}/check`;
    return firstValueFrom(this.http.post<ImportRun>(url, {}, { headers }).pipe(takeUntil(stop)));
  }
  cancel(id: string) {
    return firstValueFrom(
      this.http.post<ImportRun>(`${importsRoot}/${id}/cancel`, {}, { headers }),
    );
  }
}
