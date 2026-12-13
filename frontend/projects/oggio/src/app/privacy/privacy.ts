import { Component, inject, signal } from '@angular/core';
import { FAMILY } from '@oggio/api';

@Component({
  selector: 'og-privacy',
  templateUrl: './privacy.html',
  styleUrl: './privacy.scss',
})
export class Privacy {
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
