// Acceptance Test
// Traces to: L2-409
// Description: The swipe keys skip, tag and undo, and stand down in a field, in a control that uses them and with a modifier.
import { swipeKey } from './swipe-keys';

const press = (key: string, target: Element = document.body, held: Partial<KeyboardEvent> = {}) =>
  swipeKey({ key, ctrlKey: false, altKey: false, metaKey: false, target, ...held });

function inside(markup: string) {
  const host = document.createElement('div');
  host.innerHTML = markup;
  return host.querySelector('[data-here]')!;
}

describe('swipeKey', () => {
  it('reads the three keys for each way and U for undo', () => {
    expect(['<', ',', 'ArrowLeft'].map((key) => press(key))).toEqual(['left', 'left', 'left']);
    expect(['>', '.', 'ArrowRight'].map((key) => press(key))).toEqual(['right', 'right', 'right']);
    expect(['u', 'U'].map((key) => press(key))).toEqual(['undo', 'undo']);
    expect(['a', 'Enter', ' ', 'ArrowUp'].map((key) => press(key))).toEqual([
      null,
      null,
      null,
      null,
    ]);
  });

  it('does nothing in a field or a control that uses the keys itself', () => {
    for (const markup of [
      '<input data-here />',
      '<textarea data-here></textarea>',
      '<select data-here></select>',
      '<div contenteditable="true"><b data-here></b></div>',
      '<div role="radiogroup"><input type="radio" data-here /></div>',
      '<div role="tablist"><button data-here></button></div>',
      '<div role="menu"><button data-here></button></div>',
      '<div role="listbox"><div data-here></div></div>',
      '<div role="dialog"><button data-here></button></div>',
      '<div data-no-swipe-keys><button data-here></button></div>',
    ])
      expect([markup, press('>', inside(markup)), press('u', inside(markup))]).toEqual([
        markup,
        null,
        null,
      ]);
    expect(press('>', inside('<div><button data-here></button></div>'))).toBe('right');
  });

  it('does nothing while Ctrl, Alt or Command is held', () => {
    for (const held of [{ ctrlKey: true }, { altKey: true }, { metaKey: true }])
      expect(press('ArrowRight', document.body, held)).toBeNull();
  });
});
