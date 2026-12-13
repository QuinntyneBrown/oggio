import { afterNextRender, Directive, ElementRef, inject } from '@angular/core';
import { Router } from '@angular/router';

@Directive({
  selector: 'h1[ogPageHeading]',
  host: { tabindex: '-1' },
})
export class PageHeading {
  constructor() {
    const router = inject(Router, { optional: true });
    const heading = inject<ElementRef<HTMLHeadingElement>>(ElementRef);
    afterNextRender(() => {
      // Leave the skip link first on a fresh page. Announce the final heading
      // on in-app navigation, once even an asynchronous Today result is ready.
      if (router?.lastSuccessfulNavigation()?.previousNavigation) {
        heading.nativeElement.focus({ preventScroll: true });
      }
    });
  }
}
