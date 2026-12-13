import { Component } from '@angular/core';
import { inject, signal, effect } from '@angular/core';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { FAMILY, Notices, PlansClient, type Commitment } from '@oggio/api';
import { PageHeading, PlanForm, PlanRow, Button, InlineMessage, Progress } from '@oggio/components';
@Component({
  selector: 'og-plans',
  imports: [PageHeading, PlanForm, PlanRow, Button, InlineMessage, Progress],
  styleUrl: './plans.scss',
  templateUrl: './plans.html',
})
export class Plans {
  private readonly family = inject(FAMILY);
  private readonly notices = inject(Notices);
  private readonly api = inject(PlansClient);
  private readonly router = inject(Router);
  protected readonly setup = this.family.state()?.next === 'commitments';
  protected readonly names = [
    ...new Set(
      this.family
        .state()
        ?.steps.filter((step) => step.key === 'name' || step.key.endsWith('-name'))
        .flatMap((step) => step.values ?? []),
    ),
  ];
  protected readonly items = signal<Commitment[]>([]);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly draft = signal<Commitment>({
    ...this.blank(),
    ...JSON.parse(sessionStorage.getItem('draft.plan') ?? '{}'),
  });
  private blank(): Commitment {
    return {
      id: '',
      name: '',
      day: 'Saturday',
      start: '15:00',
      end: '16:00',
      who: this.names[0] ?? 'Everyone',
      where: '',
    };
  }
  constructor() {
    effect(() => sessionStorage.setItem('draft.plan', JSON.stringify(this.draft())));
    void this.request(async () => this.items.set(await this.api.list()));
  }
  private async request(work: () => Promise<void>) {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    try {
      await work();
    } catch (e) {
      this.error.set(
        e instanceof HttpErrorResponse && e.error?.detail
          ? e.error.detail
          : 'Couldn’t update your plans. Please try again.',
      );
    } finally {
      this.busy.set(false);
    }
  }
  protected save() {
    void this.request(async () => {
      const saved = await this.api.save(this.draft());
      this.items.update((all) => [...all.filter((x) => x.id !== saved.id), saved]);
      if (!this.setup) this.notices.pending = 'info';
      this.draft.set(this.blank());
    });
  }
  protected remove(id: string) {
    void this.request(async () => {
      await this.api.remove(id);
      if (!this.setup) this.notices.pending = 'info';
      this.items.update((all) => all.filter((item) => item.id !== id));
      if (id === this.draft().id) this.draft.set(this.blank());
    });
  }
  protected back() {
    const previous = this.family.state()?.steps.at(-2);
    if (previous) void this.router.navigate(['/setup', previous.key]);
  }
  protected finish() {
    void this.request(async () => {
      const state = await this.family.save('commitments', []);
      if (!state.next) this.notices.pending = 'success';
      sessionStorage.removeItem('draft.plan');
      await this.router.navigate(state.next ? ['/setup', state.next] : ['/today']);
    });
  }
}
