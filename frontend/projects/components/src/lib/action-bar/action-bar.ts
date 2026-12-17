import {
  afterRenderEffect,
  Component,
  DOCUMENT,
  ElementRef,
  inject,
  input,
  output,
  viewChild,
} from '@angular/core';
import { Icon } from '../icon/icon';

/**
 * On a phone, an event page's main action and Share, fixed to the bottom of the screen. The main
 * action is projected: a link, or the words that replace it. Show it below MD only.
 */
@Component({
  selector: 'og-action-bar',
  host: { class: 'og-ui' },
  imports: [Icon],
  styleUrl: './action-bar.scss',
  template: `<div
    #bar
    class="action-bar"
    [class.action-bar--static]="!fixed()"
    [class.action-bar--above-tabs]="aboveTabs()"
  >
    <button
      class="action-bar__share"
      type="button"
      [attr.aria-label]="shareLabel()"
      (click)="share.emit()"
    >
      <og-icon name="share" />
    </button>
    <div class="action-bar__main"><ng-content /></div>
  </div>`,
})
export class ActionBar {
  /** The name of the round Share button, which has no visible words. */
  readonly shareLabel = input('Share this event');
  /** The family shell's tab bar is below, so the bar sits directly above it. */
  readonly aboveTabs = input(false);
  /** Set to false to hold the bar in the page's flow, as a specimen does. */
  readonly fixed = input(true);
  readonly share = output<void>();
  private readonly bar = viewChild.required<ElementRef<HTMLElement>>('bar');

  constructor() {
    // A control that takes focus scrolls clear of the bar, and never stays under it.
    const root = inject(DOCUMENT).documentElement;
    afterRenderEffect((cleanup) => {
      const above = this.aboveTabs();
      if (!this.fixed() || typeof ResizeObserver === 'undefined') return;
      const bar = this.bar().nativeElement;
      const view = root.ownerDocument.defaultView!;
      // The tab bar's own height includes the device's safe area, so sit on its top edge.
      const tabs = above ? root.ownerDocument.querySelector('.bottom-nav') : null;
      const measure = new ResizeObserver(() => {
        const below = tabs?.checkVisibility()
          ? view.innerHeight - tabs.getBoundingClientRect().top
          : 0;
        bar.style.bottom = tabs ? `${below}px` : '';
        root.style.setProperty(
          'scroll-padding-bottom',
          `${Math.ceil(below + bar.getBoundingClientRect().height)}px`,
        );
      });
      measure.observe(bar);
      if (tabs) measure.observe(tabs);
      cleanup(() => {
        measure.disconnect();
        bar.style.bottom = '';
        root.style.removeProperty('scroll-padding-bottom');
      });
    });
  }
}
