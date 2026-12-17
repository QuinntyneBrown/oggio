// Acceptance Test
// Traces to: L2-303, L2-304
// Description: Event details are checked against their limits before a save, counted as the server counts them, and sent so that an emptied detail is removed.
import { describe, expect, it } from 'vitest';
import {
  changedOn,
  detailProblems,
  detailsToSave,
  detailValues,
  refusedProblems,
  remaining,
  textFields,
  textKeys,
} from './details-model';

const empty = detailValues({});

describe('event details', () => {
  it('holds the limits of the detail store', () => {
    expect(textKeys.map((key) => [key, textFields[key].limit])).toEqual([
      ['summary', 200],
      ['about', 600],
      ['goodToKnow', 80],
      ['ages', 40],
      ['priceNote', 120],
      ['address', 120],
      ['organiser', 80],
      ['car', 120],
      ['transit', 120],
      ['bike', 120],
      ['walk', 120],
    ]);
    expect(textFields.about.list.most).toBe(4);
    expect(textFields.goodToKnow.list.most).toBe(8);
  });

  it('starts every field as stored, or empty', () => {
    expect(empty).toEqual({
      ...Object.fromEntries(textKeys.map((key) => [key, ''])),
      status: '',
    });
    const values = detailValues({
      about: ['One.', 'Two.'],
      gettingThere: { bike: 'Racks by the café.' },
      status: 'cancelled',
    });
    expect(values.about).toBe('One.\nTwo.');
    expect(values.bike).toBe('Racks by the café.');
    expect(values.car).toBe('');
    expect(values.status).toBe('cancelled');
  });

  it('sends every key, trimmed, with null for one that is empty', () => {
    expect(detailsToSave(empty)).toEqual({
      summary: null,
      about: null,
      goodToKnow: null,
      ages: null,
      priceNote: null,
      address: null,
      organiser: null,
      gettingThere: null,
      status: null,
    });
    const sent = detailsToSave({
      ...empty,
      summary: '  Rock pools.  ',
      goodToKnow: 'Wear wellies.\n\n  Bring a towel. \n',
      walk: ' Flat. ',
      car: '   ',
      status: 'sold-out',
    });
    expect(sent.summary).toBe('Rock pools.');
    expect(sent.goodToKnow).toEqual(['Wear wellies.', 'Bring a towel.']);
    expect(sent.gettingThere).toEqual({ walk: 'Flat.' });
    expect(sent.status).toBe('sold-out');
  });

  it('round-trips stored details unchanged', () => {
    const stored = {
      summary: 'Rock pools.',
      about: ['One.', 'Two.'],
      gettingThere: { car: 'Park on Kingsway.', walk: 'Flat.' },
      status: 'sold-out' as const,
    };
    expect(detailsToSave(detailValues(stored))).toMatchObject(stored);
  });

  it('counts what remains, by the longest entry of a list', () => {
    expect(remaining('summary', '')).toBe('200 characters left');
    expect(remaining('summary', ' ' + 'a'.repeat(199) + ' ')).toBe('1 character left');
    expect(remaining('summary', 'a'.repeat(229))).toBe('29 characters over');
    expect(remaining('ages', 'a'.repeat(41))).toBe('1 character over');
    expect(remaining('goodToKnow', 'short\n' + 'a'.repeat(33))).toBe('47 characters left');
    expect(remaining('about', 'a'.repeat(600) + '\n' + 'b'.repeat(600))).toBe('0 characters left');
  });

  it('finds nothing wrong with empty or full fields', () => {
    expect(detailProblems(empty)).toEqual([]);
    expect(
      detailProblems({
        ...empty,
        summary: 'a'.repeat(200),
        about: Array(4).fill('a'.repeat(600)).join('\n'),
        goodToKnow: Array(8).fill('a'.repeat(80)).join('\n\n'),
        walk: 'Follow the path, www is not an address.',
      }),
    ).toEqual([]);
  });

  it('names a field over its limit, with too many entries or holding a web address', () => {
    expect(
      detailProblems({
        ...empty,
        summary: 'a'.repeat(229),
        about: 'a\nb\nc\nd\ne',
        goodToKnow: 'fine\n' + 'a'.repeat(81),
        organiser: 'See https://example.org',
        transit: 'Times at WWW.buses.example',
      }),
    ).toEqual([
      {
        key: 'summary',
        message: 'Summary is 29 characters too long.',
        short: 'Summary is too long',
      },
      {
        key: 'about',
        message: 'About can have up to 4 paragraphs.',
        short: 'About has too many paragraphs',
      },
      {
        key: 'goodToKnow',
        message: 'A line of Good to know is 1 character too long.',
        short: 'Good to know is too long',
      },
      {
        key: 'organiser',
        message: 'Organiser can’t hold a web address.',
        short: 'Organiser can’t hold a web address',
      },
      {
        key: 'transit',
        message: 'By transit can’t hold a web address.',
        short: 'By transit can’t hold a web address',
      },
    ]);
  });

  it('shows each field a refused save names, in the order of the page', () => {
    expect(
      refusedProblems({
        errors: {
          gettingThere: ['Leave web addresses out.'],
          ages: ['Use plain text on one line.'],
          mascot: ['This detail is not known.'],
        },
      }),
    ).toEqual([
      {
        key: 'ages',
        message: 'Use plain text on one line.',
        short: 'Ages: Use plain text on one line',
      },
      {
        key: 'car',
        message: 'Leave web addresses out.',
        short: 'Getting there: Leave web addresses out',
      },
    ]);
    expect(refusedProblems({ detail: 'No.' })).toEqual([]);
    expect(refusedProblems(null)).toEqual([]);
  });

  it('writes the day of the last change in the catalogue’s clock', () => {
    expect(changedOn('2026-06-12T15:00:00Z')).toBe('12 June');
    expect(changedOn('2026-06-13T02:00:00Z')).toBe('12 June');
  });
});
