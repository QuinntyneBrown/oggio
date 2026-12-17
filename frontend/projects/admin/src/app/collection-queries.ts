import { HttpErrorResponse } from '@angular/common/http';
import { inject, Service, signal } from '@angular/core';
import { ruleProblem } from './collection-words';
import { CollectionsApi, type RuleMatch } from './collections-api';

/** What a query finds, or why it finds nothing. */
export interface QueryAnswer extends RuleMatch {
  problem: string;
  failed: boolean;
}

const nothing: QueryAnswer = { count: 0, events: [], noPicture: 0, problem: '', failed: false };

/** What the queries of a page's carousels find (L2-329 criterion 4). Each is asked for once while its editor is open. */
@Service({ autoProvided: false })
export class CollectionQueries {
  private readonly api = inject(CollectionsApi);
  private readonly asked = new Set<string>();
  private readonly answers = signal<ReadonlyMap<string, QueryAnswer>>(new Map());

  /** The answer, once there is one. */
  of(query: string) {
    return this.answers().get(query.trim());
  }
  ask(queries: readonly string[]) {
    for (const query of queries) if (!this.asked.has(query)) void this.find(query);
  }
  retry(query: string) {
    return this.find(query.trim());
  }
  private async find(query: string) {
    this.asked.add(query);
    this.set(query, await this.answer(query));
  }
  private async answer(query: string): Promise<QueryAnswer> {
    const problem = ruleProblem(query);
    if (problem) return { ...nothing, problem };
    try {
      return { ...nothing, ...(await this.api.match(query)) };
    } catch (error) {
      const refusal = error instanceof HttpErrorResponse ? error.error : null;
      return refusal?.field === 'rule'
        ? { ...nothing, problem: refusal.detail }
        : { ...nothing, failed: true };
    }
  }
  private set(query: string, answer: QueryAnswer) {
    this.answers.update((all) => new Map(all).set(query, answer));
  }
}
