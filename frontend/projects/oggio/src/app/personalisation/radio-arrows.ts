/** Arrow keys move through a radio group of buttons, as native radios do (L2-316). */
export function radioArrows(event: KeyboardEvent) {
  const keys = ['ArrowRight', 'ArrowDown', 'ArrowLeft', 'ArrowUp'];
  if (!keys.includes(event.key)) return;
  const group = (event.currentTarget as HTMLElement).querySelectorAll<HTMLElement>(
    '[role="radio"]',
  );
  const items = [...group];
  const at = items.indexOf(document.activeElement as HTMLElement);
  if (at < 0) return;
  event.preventDefault();
  const step = keys.indexOf(event.key) < 2 ? 1 : -1;
  const next = items[(at + step + items.length) % items.length];
  next.focus();
  next.click();
}
