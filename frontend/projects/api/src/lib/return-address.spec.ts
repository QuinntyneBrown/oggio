// Acceptance Test
// Traces to: L2-163
// Description: Keep only recognised family paths before sign-in and when setup resumes.
import { returnAddress } from './return-address';

it('keeps an exact family path and its query and fragment, up to 256 characters', () => {
  for (const value of [
    '/',
    '/account',
    '/explore?city=North%20York',
    '/plans?view=week#sunday',
    '/setup/commitments',
    '/household/edit/about',
    '/household/edit/children/10/name',
    '/share/event/0123456789abcdef',
    '/share/event/' + 'A1'.repeat(32),
    '/share/film/-33856',
    '/today?' + 'x'.repeat(249),
  ]) {
    expect(returnAddress(value)).toBe(value);
  }
});

it('drops auth loops, unknown paths and malformed destinations silently', () => {
  for (const value of [
    null,
    '',
    'https://outside.example',
    '//outside.example',
    '/sign-in',
    '/sign-up',
    '/auth/google/callback',
    '/account/unknown',
    '/share',
    '/share/event/short',
    '/share/event/' + 'a'.repeat(17),
    '/share/film/dune',
    '/share/place/24',
    '/share/film/24/more',
    '/household/edit/commitments',
    '/household/edit/children/0/name',
    '/setup/drive',
    '/setup/../today',
    '/today?bad=\\',
    '/today?bad=%5C',
    '/today?bad=%0D',
    '/today?bad=%EF%BF%BD',
    '/today?bad=%',
    '/today?bad=two words',
    '/today?' + 'x'.repeat(250),
  ]) {
    expect(returnAddress(value)).toBeNull();
  }
});
