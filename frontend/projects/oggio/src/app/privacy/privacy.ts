import { Appearance, Button, Dialog, Icon, InlineMessage } from '@oggio/components';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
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
  protected readonly busy = signal(false);
  private readonly api = inject(FAMILY);
  private readonly router = inject(Router);
  private readonly appearance = inject(Appearance);
  protected readonly names = computed(() => {
    const names =
      this.api
        .state()
        ?.steps.filter((s) => s.kind === 'name')
        .flatMap((s) => s.values ?? []) ?? [];
    return new Intl.ListFormat('en-CA').format(names) || 'your answers';
  });
  protected show() {
    this.error.set(false);
    this.open.set(true);
  }
  protected async erase() {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set(false);
    try {
      await this.api.erase();
      this.appearance.set('system');
      await this.router.navigate(['/'], { replaceUrl: true, info: 'deleted' });
    } catch {
      this.error.set(true);
    } finally {
      this.busy.set(false);
    }
  }
}
