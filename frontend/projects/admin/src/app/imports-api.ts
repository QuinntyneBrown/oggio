import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export interface ImportOptions {
  /** Whether this person may publish imported events straight away. */
  live: boolean;
  fields: { name: string; type: string; required: boolean; note: string }[];
  example: string;
}

export const importsRoot = '/api/admin/jobs/imports';

@Service()
export class ImportsApi {
  private readonly http = inject(HttpClient);
  options() {
    return firstValueFrom(this.http.get<ImportOptions>(importsRoot + '/options'));
  }
}
