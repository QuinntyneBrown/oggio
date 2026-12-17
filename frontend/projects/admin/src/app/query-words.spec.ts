// Acceptance Test
// Traces to: L2-250, L2-354
// Description: A query is split into its parts, and what fits at the caret is suggested from the words of its language.
import type { PickedEvent } from './carousels-api';
import { EventSearch } from './event-search';
import { examples, jobWords } from './job-query';
import { accept, parts, suggest } from './query-words';

const event = (venue: string, category: string | null) =>
  ({
    venue,
    facts: { category, city: 'Toronto', organiser: '', activity: ['Art'] },
  }) as PickedEvent;
const picker = new EventSearch().words([event('Park', 'Music'), event('Gallery "One"', 'Art')]);
const jobs = jobWords('Sources', [
  { status: 'Healthy', failures: 10 },
  { status: 'Failed', failures: 2 },
  { status: 'Failed', failures: null },
]);

const labels = (text: string, words = picker, caret = text.length) =>
  suggest(text, caret, words).items.map((item) => item.label);
const type = (text: string, label: string, caret = text.length, words = picker) =>
  accept(text, suggest(text, caret, words), label);

describe('query words', () => {
  it('names each part and loses none of the text', () => {
    const text = 'prize = 0 AND (city IN ("North York") OR date >= 2026-06-10) ORDER BY score';
    expect(parts(text, picker).map((p) => p.kind + ':' + p.text)).toEqual([
      ...[
        'error:prize',
        'op:=',
        'value:0',
        'keyword:AND',
        'mark:(',
        'field:city',
        'op:IN',
        'mark:(',
      ],
      ...['value:"North York"', 'mark:)', 'keyword:OR', 'field:date', 'op:>=', 'value:2026-06-10'],
      ...['mark:)', 'keyword:ORDER', 'keyword:BY', 'field:score'],
    ]);
    for (const p of parts(text, picker)) expect(text.startsWith(p.text, p.start)).toBe(true);
  });
  it('waits for the last word before it calls it wrong', () => {
    expect(parts('pri', picker)[0].kind).toBe('plain');
    expect(parts('prz', picker)[0].kind).toBe('error');
    expect(parts('pri = 0', picker)[0].kind).toBe('error');
    expect(parts('city = "North Yo', picker)[2]).toMatchObject({
      kind: 'value',
      text: '"North Yo',
    });
  });
  it('finds nothing wrong in the examples', () => {
    for (const [text, dataset] of [
      [examples[0], 'Runs'],
      [examples[1], 'Sources'],
      [examples[2], 'SourceRuns'],
    ] as const)
      expect(parts(text, jobWords(dataset, [])).filter((p) => p.kind === 'error')).toEqual([]);
  });
  it('offers fields, then operators, values and what may follow', () => {
    expect(labels('')).toHaveLength(7);
    expect(labels('dr')).toEqual(['driveMinutes']);
    expect(labels('category ')).toEqual(['=', '!=', 'IN (', '~']);
    expect(labels('category = ')).toEqual(['"Art"', '"Music"', 'null']);
    expect(labels('category = "m')).toEqual(['"Music"']);
    expect(labels('category IN ("Art", ')).toEqual(['"Art"', '"Music"', 'null']);
    expect(labels('category IN ("Art"')).toEqual([')']);
    expect(labels('category IN ("Art") ')).toEqual(['AND', 'OR', 'ORDER BY']);
    expect(labels('price = 0 AND NOT (ven')).toEqual(['venue']);
    expect(labels('price = 0 ORDER BY score ')).toEqual(['ASC', 'DESC']);
    expect(labels('price = 0 ORDER BY score ASC ')).toEqual([]);
    expect(labels('price')).toEqual([]);
    expect(labels('prize ')).toEqual([]);
  });
  it('knows the steps and values of the runs and sources', () => {
    expect(labels('status = ', jobs)).toEqual(['"Failed"', '"Healthy"']);
    expect(labels('failures >= ', jobs)).toEqual(['2', '10']);
    expect(labels('lastAttempt < ', jobs)).toEqual(['ago(1d)', 'ago(7d)', 'ago(30d)']);
    expect(labels('Sources | ', jobs)).toEqual(['where', 'order by', 'summarize']);
    expect(labels('Sources ', jobs)).toEqual(['| where', '| order by', '| summarize']);
    expect(labels('Runs', jobs)).toEqual([]);
    expect(labels('Sou', jobs)).toEqual(['Sources', 'SourceRuns']);
    expect(labels('name IS ', jobs)).toEqual(['NULL', 'NOT NULL']);
  });
  it('puts a suggestion in the place of the word at the caret', () => {
    expect(type('pri AND score >= 60', 'price', 3)).toEqual({
      text: 'price AND score >= 60',
      caret: 6,
    });
    expect(type('category IN ("Ar)', '"Art"').text).toBe('category IN ("Art" ');
    expect(type('category ', 'IN (').text).toBe('category IN (');
    expect(type('category IN ("Art"', ')').text).toBe('category IN ("Art") ');
    expect(type('price = 0 AND category = "Mus AND score = 1', '"Music"', 29).text).toBe(
      'price = 0 AND category = "Music" AND score = 1',
    );
  });
});
