import { Component, computed, DestroyRef, inject, signal, viewChild } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { FAMILY, setupDestination, setupFailure, setupProgress, setupRoute } from '@oggio/api';
import { Footer, OnboardingShell } from '@oggio/components';
import { HouseholdFields } from '../household/fields/household-fields';
import { groups } from './groups';

@Component({
  imports: [Footer, HouseholdFields, OnboardingShell],
  host: { class: 'og-ui' },
  selector: 'og-setup-group',
  styleUrl: './setup-group.scss',
  templateUrl: './setup-group.html',
})
export class SetupGroup {
  private readonly api = inject(FAMILY);
  private readonly router = inject(Router);
  private readonly lifetime = inject(DestroyRef);
  protected readonly household = this.api.state()!;
  protected readonly group: keyof typeof groups = inject(ActivatedRoute).snapshot.data['step'];
  protected readonly copy = groups[this.group];
  protected readonly progress = setupProgress(this.household, this.copy.first);
  protected readonly fields = viewChild(HouseholdFields);
  protected readonly saving = signal(false);
  protected readonly errors = signal<Record<string, string[]>>({});
  private readonly failure = signal<ReturnType<typeof setupFailure> | undefined>(undefined);
  protected readonly summary = computed(() => {
    const failure = this.failure();
    if (failure && (!failure.keyed || Object.keys(this.errors()).length)) return failure;
    return undefined;
  });

  protected back() {
    if (this.saving()) return;
    void this.router.navigateByUrl(
      setupDestination(this.router, ['/setup', this.progress.previous]),
    );
  }

  protected async save() {
    const fields = this.fields();
    if (this.saving() || !fields?.valid()) return;
    this.failure.set(undefined);
    if (!fields.checkAges()) return;
    this.saving.set(true);
    try {
      const state = await this.api.save(this.group, fields.answer());
      sessionStorage.removeItem('draft.' + this.group);
      if (this.lifetime.destroyed) return;
      await this.router.navigateByUrl(setupDestination(this.router, setupRoute(state)));
    } catch (error) {
      if (this.lifetime.destroyed) return;
      const failure = setupFailure(error);
      this.errors.set(failure.fields);
      this.failure.set(failure);
    } finally {
      this.saving.set(false);
    }
  }
}
