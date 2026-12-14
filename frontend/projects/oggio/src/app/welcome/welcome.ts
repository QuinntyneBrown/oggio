import { Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { FAMILY } from '@oggio/api';
import { Alert, Button, Icon, Link, WelcomeScreen } from '@oggio/components';

@Component({
  imports: [Alert, Button, Icon, Link, WelcomeScreen],
  selector: 'og-welcome',
  styleUrl: './welcome.scss',
  templateUrl: './welcome.html',
})
export class Welcome {
  private readonly api = inject(FAMILY);
  private readonly router = inject(Router);
  protected readonly deleted = this.router.currentNavigation()?.extras.info === 'deleted';
  protected readonly resume = computed(() => {
    const state = this.api.state();
    const step = state?.steps.find((s) => s.key === state.next);
    if (!step) return undefined;
    const name = state?.steps.find((s) => s.key === 'name')?.values?.[0];
    return {
      heading: name ? 'Welcome back, ' + name + '.' : 'Welcome back.',
      question: step.question,
    };
  });
  protected readonly pending = signal(false);
  protected readonly error = signal(false);

  protected async start(over = false) {
    if (this.pending()) return;
    this.pending.set(true);
    this.error.set(false);
    if (over) {
      try {
        await this.api.erase();
      } catch {
        this.error.set(true);
        this.pending.set(false);
        return;
      }
    }
    try {
      const state = await this.api.open();
      await this.router.navigate(state.next ? ['/setup', state.next] : ['/today']);
    } catch {
      await this.router.navigate(['/unavailable']);
    } finally {
      this.pending.set(false);
    }
  }
}
