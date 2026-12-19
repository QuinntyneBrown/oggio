// Acceptance Test
// Traces to: L2-407, L2-408
// Description: The deck keeps its order, counts tagged and skipped cards, and goes back one swipe at a time.
import { Deck } from './deck';

describe('Deck', () => {
  it('walks the cards in the order dealt and ends after the last', () => {
    const deck = new Deck();
    deck.deal(['a', 'b', 'c']);
    expect([deck.top(), deck.behind(), deck.number()]).toEqual(['a', ['b', 'c'], 1]);
    deck.step('left');
    deck.step('right', ['Date Night']);
    expect([deck.top(), deck.behind(), deck.number(), deck.done()]).toEqual(['c', [], 3, false]);
    deck.step('right');
    expect([deck.top(), deck.number(), deck.done()]).toEqual([null, 3, true]);
    expect([deck.tagged(), deck.skipped()]).toEqual([1, 1]);
  });

  it('goes back one swipe and answers with what it added', () => {
    const deck = new Deck();
    deck.deal(['a', 'b']);
    deck.step('right', ['Date Night', 'Rainy day']);
    deck.step('left');
    expect(deck.back()).toEqual({ id: 'b', direction: 'left', added: [] });
    expect(deck.back()).toEqual({
      id: 'a',
      direction: 'right',
      added: ['Date Night', 'Rainy day'],
    });
    expect(deck.back()).toBeUndefined();
    expect([deck.top(), deck.tagged(), deck.skipped()]).toEqual(['a', 0, 0]);
  });

  it('starts at a named card, starts again, and is never done while empty', () => {
    const deck = new Deck();
    expect(deck.done()).toBe(false);
    deck.deal(['a', 'b', 'c'], 'c');
    expect(deck.number()).toBe(3);
    deck.step('left');
    deck.restart();
    expect([deck.top(), deck.history()]).toEqual(['a', []]);
    deck.deal(['a', 'b'], 'gone');
    expect(deck.top()).toBe('a');
  });
});
