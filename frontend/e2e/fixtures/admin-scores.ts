import type { ScorePage } from '../../projects/admin/src/app/models';
import type { AdminServer } from './admin-api';

const factors = [
  ['What families say', 35, 94, 'Parents say it kept both children busy.'],
  ['Made for children', 25, 96, 'Designed for ages 4 to 10.'],
  ['Value', 15, 88, 'Adults are free.'],
  ['Runs as listed', 15, 90, 'Ran on all nine listed dates.'],
  ['Easy to get to', 10, 70, 'Free parking fills by 11.'],
] as const;

/** An engine score of 91 from 23 sources, unless a test says otherwise. */
export function score(api: AdminServer, id: string, changes: Partial<ScorePage> = {}) {
  const page: ScorePage = {
    event: api.data.events.find((event) => event.id === id)!,
    number: 91,
    engineNumber: 91,
    overridden: false,
    note: null,
    proposed: null,
    sources: 23,
    scoredAt: '2026-06-09T08:10:00Z',
    cause: null,
    version: 'v1',
    factors: factors.map(([label, weight, rating, reason]) => ({
      label,
      weight,
      rating,
      contribution: (rating * weight) / 100,
      reason,
    })),
    history: [
      { kind: 'scored', number: 91, from: null, actor: null, at: '2026-06-09T08:10:00Z' },
      { kind: 'first', number: 89, from: null, actor: null, at: '2026-05-28T08:10:00Z' },
    ],
    ...changes,
  };
  api.scores.set(id, page);
  return page;
}

/** Fewer than five sources: no number and no ratings. */
export function unscored(api: AdminServer, id: string) {
  const page = score(api, id);
  return score(api, id, {
    number: null,
    engineNumber: null,
    sources: 3,
    factors: page.factors.map((factor) => ({
      ...factor,
      rating: null,
      contribution: null,
      reason: null,
    })),
    history: [{ kind: 'scored', number: null, from: null, actor: null, at: page.scoredAt! }],
  });
}
