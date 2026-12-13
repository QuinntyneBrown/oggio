import { Directive, inject, input } from '@angular/core';
import { Router } from '@angular/router';

// Preserve native links for fragments, external destinations and modified clicks.
@Directive({
  selector: 'a[ogDestination]',
  host: { '[attr.href]': 'destination()', '(click)': 'follow($event)' },
})
export class Destination {
  readonly destination = input.required<string>({ alias: 'ogDestination' });
  readonly reload = input(false);
  private readonly router = inject(Router, { optional: true });
  protected follow(event: MouseEvent) {
    const href = this.destination();
    if (
      this.reload() ||
      !this.router ||
      !/^\/(?!\/)/.test(href) ||
      event.defaultPrevented ||
      event.button !== 0 ||
      event.metaKey ||
      event.ctrlKey ||
      event.shiftKey ||
      event.altKey
    )
      return;
    event.preventDefault();
    void this.router.navigateByUrl(href);
  }
}
