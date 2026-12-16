import { DatePipe, NgOptimizedImage, NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { Router } from '@angular/router';
import { groups } from '../setup-group/groups';
import { FAMILY, homePick, originalHomePick } from '@oggio/api';
import {
  Alert,
  BrandMark,
  Button,
  Icon,
  Link,
  PageHeading,
  SkipLink,
  Toast,
} from '@oggio/components';

@Component({
  imports: [
    Alert,
    BrandMark,
    Button,
    DatePipe,
    Icon,
    Link,
    NgOptimizedImage,
    NgTemplateOutlet,
    PageHeading,
    SkipLink,
    Toast,
  ],
  host: { class: 'og-ui' },
  selector: 'og-welcome',
  styleUrl: './welcome.scss',
  templateUrl: './welcome.html',
})
export class Welcome {
  private readonly api = inject(FAMILY);
  private readonly router = inject(Router);
  protected readonly pick = linkedSignal(homePick());
  protected readonly fallback = originalHomePick;
  private readonly arrival = this.router.currentNavigation()?.extras.info;
  protected readonly deleted = this.arrival === 'deleted';
  /** L2-159: said once, straight after signing out. A reload shows Welcome without it. */
  protected readonly signedOut = this.arrival === 'signed-out';
  protected readonly resume = computed(() => {
    const state = this.api.state();
    const step = state?.steps.find(
      (s) => s.key === (state.next === 'about' || state.next === 'home' ? 'name' : state.next),
    );
    const key = state?.next;
    const question =
      key === 'partner' || key === 'children' || key === 'driving'
        ? groups[key].question
        : step?.question;
    if (!question) return undefined;
    const name = state?.steps.find((s) => s.key === 'name')?.values?.[0];
    return {
      heading: name ? 'Welcome back, ' + name + '.' : 'Welcome back.',
      question,
    };
  });
  protected readonly pending = signal(false);
  protected readonly action = computed(() => (this.resume() ? 'Carry on' : 'Find events'));
  protected readonly error = signal(false);

  /** L2-159: an account is offered here and never required. Welcome is where sign-in returns to. */
  protected signIn() {
    void this.router.navigate(['/sign-in'], { queryParams: { return: '/' } });
  }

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
      const next = state.next === 'name' || state.next === 'home' ? 'about' : state.next;
      await this.router.navigate(next ? ['/setup', next] : ['/today']);
    } catch {
      await this.router.navigate(['/unavailable']);
    } finally {
      this.pending.set(false);
    }
  }
}
