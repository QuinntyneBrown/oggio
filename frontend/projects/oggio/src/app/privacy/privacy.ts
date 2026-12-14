import { Button, Dialog, Icon, InlineMessage } from '@oggio/components';
import { Component, inject, input, signal } from '@angular/core';
import { FAMILY } from '@oggio/api';

@Component({
  selector: 'og-privacy',
  imports: [Button, Dialog, Icon, InlineMessage],
  templateUrl: './privacy.html',
  styleUrl: './privacy.scss',
})
export class Privacy {
  readonly household = input(false);
  protected readonly open = signal(false);
  protected readonly error = signal(false);
  protected readonly api = inject(FAMILY);
  protected async erase() {
    try {
      await this.api.erase();
      location.replace('/');
    } catch {
      this.error.set(true);
    }
  }
}
