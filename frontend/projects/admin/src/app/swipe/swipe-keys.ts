import type { Direction } from './deck';

/** Where a swipe key belongs to something else: a field, or a control that uses the arrow keys itself. */
const elsewhere =
  'input, textarea, select, [contenteditable]:not([contenteditable="false"]), [role="radiogroup"], ' +
  '[role="tablist"], [role="menu"], [role="listbox"], [role="dialog"], [role="alertdialog"], dialog, ' +
  '[data-no-swipe-keys]';

/**
 * What a key press asks of the deck (L2-409): `<`, `,` and Left Arrow skip; `>`, `.` and Right Arrow tag; `U`
 * undoes. Nothing while a modifier is held or the focus is somewhere the key means something else.
 */
export function swipeKey(event: {
  key: string;
  ctrlKey: boolean;
  altKey: boolean;
  metaKey: boolean;
  target: EventTarget | null;
}): Direction | 'undo' | null {
  if (event.ctrlKey || event.altKey || event.metaKey) return null;
  const target = event.target as Element | null;
  if (target?.closest?.(elsewhere)) return null;
  switch (event.key) {
    case '<':
    case ',':
    case 'ArrowLeft':
      return 'left';
    case '>':
    case '.':
    case 'ArrowRight':
      return 'right';
    case 'u':
    case 'U':
      return 'undo';
    default:
      return null;
  }
}
