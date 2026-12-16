import { HttpErrorResponse } from '@angular/common/http';

/** The API rejects a whole setup group. Keep a network failure separate from any field. */
export function setupFailure(error: unknown) {
  const problem = error instanceof HttpErrorResponse ? error.error : null;
  const fields: Record<string, string[]> = problem?.errors ?? {};
  const detail: string | undefined = problem?.detail;
  const keyed = Object.keys(fields).length > 0;
  return {
    fields,
    keyed,
    heading: keyed
      ? 'Some answers need another look.'
      : detail || 'Couldn’t save. Please try again.',
    note: keyed || detail ? undefined : 'Your answer is still here.',
  };
}
