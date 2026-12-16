import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  Injector,
  signal,
  viewChild,
} from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import { FAMILY, setupProgress } from '@oggio/api';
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
  private readonly injector = inject(Injector);
  private readonly alert = viewChild<ElementRef<HTMLElement>>('summary');
  protected readonly household = this.api.state()!;
  protected readonly group: keyof typeof groups = inject(ActivatedRoute).snapshot.data['step'];
  protected readonly copy = groups[this.group];
  protected readonly progress = setupProgress(this.household, this.copy.first);
  protected readonly fields = viewChild(HouseholdFields);
  protected readonly saving = signal(false);
  protected readonly errors = signal<Record<string, string[]>>({});
  private readonly failure = signal('');
  protected readonly message = computed(() =>
    Object.keys(this.errors()).length ? 'Some answers need another look.' : this.failure(),
  );

  protected back() {
    if (this.saving()) return;
    const hasPartner = this.household.steps.some((step) => step.key === 'partner-name');
    const previous =
      this.group === 'driving'
        ? 'location'
        : this.group === 'children' && hasPartner
          ? 'partner'
          : 'about';
    void this.router.navigate(['/setup', previous]);
  }

  protected async save() {
    const fields = this.fields();
    if (this.saving() || !fields?.valid() || !fields.checkAges()) return;
    this.saving.set(true);
    this.failure.set('');
    try {
      const state = await this.api.save(this.group, fields.answer());
      if (this.lifetime.destroyed) return;
      await this.router.navigate(state.next ? ['/setup', state.next] : ['/today']);
    } catch (error) {
      if (this.lifetime.destroyed) return;
      const problem = error instanceof HttpErrorResponse ? error.error : null;
      if (problem?.errors && Object.keys(problem.errors).length) this.errors.set(problem.errors);
      else this.failure.set(problem?.detail || 'Couldn’t save. Please try again.');
      afterNextRender(() => this.alert()?.nativeElement.focus(), { injector: this.injector });
    } finally {
      this.saving.set(false);
    }
  }
}
