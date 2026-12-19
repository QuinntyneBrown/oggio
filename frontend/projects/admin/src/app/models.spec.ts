// Acceptance Test
// Traces to: L2-115, L2-116, L2-117
// Description: Only published events with a described, explicitly chosen cover can go live.
import { describe, expect, it } from 'vitest';
import { eventRow, type AdminEvent } from './models';
import { fileError } from './upload';

const photo = {
  id: 'one',
  alt: 'A trio on stage',
  src: '/one.jpg',
  size: '800 KB',
  dims: '1800 × 1000',
  uploadedBy: 'Maya',
  uploadedAt: 'Today',
};
const event: AdminEvent = {
  id: 'festival',
  title: 'Winter concert',
  venue: 'Town Hall',
  organiser: 'Arts Centre',
  day: 'Sat',
  date: '19 Dec',
  isoDate: '2026-12-19',
  time: '2:00 PM',
  cost: 'Free',
  published: true,
  coverId: photo.id,
  images: [photo],
};

describe('event list', () => {
  it('searches title, venue and organiser without regard to case', () => {
    expect(eventRow(event, 'current').keywords).toBe('winter concert town hall arts centre');
  });
  it('allows a described cover, even with incomplete secondary photos', () => {
    const row = eventRow(
      { ...event, images: [photo, { ...photo, id: 'two', alt: '' }] },
      'current',
    );
    expect(row.issue).toBe('1 missing alt text');
    expect(row.actions[4].disabled).toBe(false);
  });
  it.each([
    [event, 'festival', 'Already on the home page'],
    [{ ...event, published: false }, 'other', 'Draft — publish it first'],
    [{ ...event, images: [] }, 'other', 'Needs a cover image'],
    [{ ...event, coverId: null }, 'other', 'Needs a cover image'],
    [{ ...event, images: [{ ...photo, alt: '  ' }] }, 'other', 'Cover needs alt text'],
  ] as const)('disables invalid publication %#', (data, id, message) => {
    const row = eventRow(data, id);
    expect(row.actions[4].disabled).toBe(true);
    expect(row.live ? row.actions[4].label : row.reason).toBe(message);
    expect(row.actions[0].label).toBe('Manage images');
  });
});
describe('photo selection', () => {
  it('rejects unsupported and oversized files before uploading', () => {
    expect(fileError(new File(['data'], 'image.gif', { type: 'image/gif' }))).toMatch(/JPG or PNG/);
    expect(
      fileError(new File([new Uint8Array(8388609)], 'image.png', { type: 'image/png' })),
    ).toMatch(/8 MB/);
    expect(fileError(new File(['data'], 'image.jpg', { type: 'image/jpeg' }))).toBe('');
  });
});
