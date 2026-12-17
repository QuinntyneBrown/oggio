import { Component, input } from '@angular/core';
import { Button, Icon } from '@oggio/components';
import type { Feedback } from './feedback';

/** Copies a collection's address and says so (L2-325 criterion 6). */
@Component({
  selector: 'og-copy-link',
  imports: [Button, Icon],
  template: `<og-button variant="secondary" size="sm" (activated)="copy()"
    ><og-icon name="link" />Copy link<span class="sr-only"> to {{ name() }}</span></og-button
  >`,
})
export class CopyLink {
  readonly name = input.required<string>();
  /** Without `https://`, as it is announced. */
  readonly address = input.required<string>();
  readonly feedback = input.required<Feedback>();
  protected async copy() {
    try {
      await navigator.clipboard.writeText('https://' + this.address());
      this.feedback().show('Link copied · ' + this.address());
    } catch {
      this.feedback().error('Couldn’t copy. The link is ' + this.address());
    }
  }
}
