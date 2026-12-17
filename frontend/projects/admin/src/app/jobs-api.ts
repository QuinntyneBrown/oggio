import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import type { Row } from './job-query';

export type Source = Row & {
  id: string;
  name: string;
  status: string;
  host: string;
  /** Where it is read, without the query string. */
  url?: string;
  lastGoodRun: string | null;
  nextDue: string | null;
  lastSuccess: string | null;
};
export type Run = Row & {
  id: string;
  job: string;
  status: string;
  startedAt: string | null;
  queuedAt: string;
  endedAt: string | null;
  checked: number | null;
  failed?: number;
};
/** What one format of source supplied on one day, in UTC. The format is null once the source is gone. */
export interface Read {
  day: string;
  format: string | null;
  count: number;
}
export type Attempt = Row & { source: string; status: string; startedAt: string; run: string };
export interface Detail {
  job: string;
  id: string;
  trigger: string;
  scope: string;
  selected: string[];
  status: string;
  queuedAt: string;
  startedAt: string | null;
  endedAt: string | null;
  upcoming: number | null;
  uniqueChecked: number | null;
  version: string | null;
  execution: string | null;
  platform: string | null;
  reason: string | null;
  results: Attempt[];
  scores?: { scored: number; failed: number; new: number; unchanged: number };
  actor: string | null;
}
export interface Dashboard {
  filmStatus?: string;
  environment: string;
  now: string;
  schedule: string | null;
  scoring: string | null;
  sources: Source[];
  unavailable: Source[];
  runs: Run[];
  read?: Read[];
  /** What each source supplied on its last seven reads, oldest first. */
  trends?: Record<string, number[]>;
}
export interface Mapping {
  url: string;
  name: string;
  region: string;
  format: string;
  zone: string;
  venue: string;
  latitude: number | null;
  longitude: number | null;
  terms: string;
  credit: string;
  usage: string;
}
export interface Revision {
  id: string;
  version: number;
  mapping: Mapping;
  action: string;
  enabled: boolean;
  approved: boolean;
  changedAt: string;
  actor: string;
}
export interface Preview {
  localTimes?: boolean | null;
  format: string;
  links: string[];
  accepted: number;
  rejected: number;
  duplicates: number;
  venues: string[];
  blocker: string | null;
  samples: {
    title: string;
    venue: string;
    start: string;
    end: string;
    price: number | null;
    minAge: number;
    maxAge: number;
    url: string;
  }[];
}

const root = '/api/admin/jobs';
@Service()
export class JobsApi {
  private readonly http = inject(HttpClient);
  private get<T>(path: string) {
    return firstValueFrom(this.http.get<T>(root + path));
  }
  private post<T>(path: string, body: unknown) {
    return firstValueFrom(
      this.http.post<T>(root + path, body, { headers: { 'X-Oggio-Admin': '1' } }),
    );
  }
  dashboard() {
    return this.get<Dashboard>('');
  }
  async attempts() {
    return (await this.get<{ run: string; result: Attempt }[]>('/attempts')).map((a) => ({
      ...a.result,
      run: a.run,
    }));
  }
  run(id: string) {
    return this.get<Detail>('/runs/' + encodeURIComponent(id));
  }
  start(requestId: string, sources: string[] | null, reviewed?: string[]) {
    return this.post<{ id: string; existing: boolean }>('/runs', {
      requestId,
      all: sources === null,
      reviewed,
      sources,
    });
  }
  revisions(id: string) {
    return this.get<Revision[]>('/sources/' + encodeURIComponent(id));
  }
  save(mapping: Mapping, action: string, revision?: Revision, permission = false) {
    return this.post<Revision>('/sources', {
      mapping,
      action,
      id: revision?.id,
      version: revision?.version ?? 0,
      permission,
    });
  }
  /** Pauses a source added in Admin, or lets it run again. */
  async change(id: string, action: 'pause' | 'resume') {
    const [latest] = await this.revisions(id);
    return this.save(latest.mapping, action, latest);
  }
  preview(mapping: Mapping, revision?: Revision) {
    return this.post<Preview>('/preview', { mapping, action: 'preview', id: revision?.id });
  }
}
