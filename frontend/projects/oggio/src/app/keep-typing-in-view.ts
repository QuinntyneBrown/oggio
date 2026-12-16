import { DestroyRef, DOCUMENT, inject } from '@angular/core';

const typed =
  'input:not([type=checkbox], [type=radio], [type=range], [type=button], [type=submit]), textarea';

/**
 * Keeps the field being typed in on screen. The on-screen keyboard shrinks the
 * visible part of the page after the field takes focus, and not every phone
 * browser scrolls the field back above it. Call in an injection context.
 */
export function keepTypingInView() {
  const document = inject(DOCUMENT);
  const window = document.defaultView;
  const view = window?.visualViewport;
  if (!window || !view) return;
  const reveal = () => {
    const field = document.activeElement;
    if (!field?.matches(typed)) return;
    // Resizing the visual viewport can also shrink the scrollable setup answers.
    if (field.closest('.onboard__panes')) field.scrollIntoView({ block: 'nearest' });
    const box = field.getBoundingClientRect();
    const gap = 16;
    const below = box.bottom + gap - (view.offsetTop + view.height);
    const above = box.top - gap - view.offsetTop;
    if (below > 0) window.scrollBy(0, Math.min(below, above));
    else if (above < 0) window.scrollBy(0, above);
  };
  // After the page has laid out for the new height.
  const settle = () => window.requestAnimationFrame(reveal);
  view.addEventListener('resize', settle);
  document.addEventListener('focusin', settle);
  inject(DestroyRef).onDestroy(() => {
    view.removeEventListener('resize', settle);
    document.removeEventListener('focusin', settle);
  });
}
