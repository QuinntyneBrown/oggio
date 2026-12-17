// Acceptance Test
// Traces to: L2-293, L2-300
// Description: Build an event's address from what a card shows, as the server builds it.
import { eventLink } from '@oggio/components';

const id = '3f9a1c2b4d5e6f70a1b2c3d4e5f60718293a4b5c6d7e8f90112233445566778899';

it('builds the address from the title, the venue and the first 16 characters of the ID', () => {
  expect(eventLink('Animal tales storytime', 'Rockcliffe Park branch', id)).toBe(
    '/e/animal-tales-storytime-rockcliffe-park-branch-3f9a1c2b4d5e6f70',
  );
  // Accents are removed, and anything else that is not a letter or digit separates words.
  expect(eventLink('Fête à Montréal!', '  L’Île — 2e étage ', id)).toBe(
    '/e/fete-a-montreal-l-ile-2e-etage-3f9a1c2b4d5e6f70',
  );
  // Today's picks carry the same ID in upper case.
  expect(eventLink('Swim', 'Pool', id.toUpperCase())).toBe('/e/swim-pool-3f9a1c2b4d5e6f70');
  // At most 80 characters of words, with no hyphen left at the end.
  const long = eventLink('a'.repeat(79) + ' b', 'venue', id)!;
  expect(long).toBe('/e/' + 'a'.repeat(79) + '-3f9a1c2b4d5e6f70');
  expect(eventLink('!!!', '…', id)).toBe('/e/3f9a1c2b4d5e6f70');
});

it('gives no address to a card with no event ID, such as a sample or an imported file', () => {
  expect(eventLink('Swim', 'Pool', undefined)).toBeNull();
  expect(eventLink('Swim', 'Pool', '')).toBeNull();
});
