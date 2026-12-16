import { HttpErrorResponse } from '@angular/common/http';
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
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FAMILY, type Household } from '@oggio/api';
import { Alert, Button, Icon, List, PageHeading, RowLink } from '@oggio/components';
import { childShortcuts, householdAnswers, sections, type Section } from './answers';
import { HouseholdFields, type EditGroup } from './fields/household-fields';

const leads: Record<Section, string> = {
  about: 'We’ll use your name and who’s at home to shape every pick.',
  partner: 'Picks should be fun for both of you, not just the kids.',
  children: 'Ages keep picks safe and suitable. Interests make them good.',
  faith:
    'It helps us suggest festivals and community events, and steer clear of clashes with services. Entirely optional.',
  location:
    'We only need a rough area to find what’s near. A city or the start of your postal code is plenty.',
  driving: 'So we never pick something you can’t reach, or that has you driving all afternoon.',
};

@Component({
  imports: [Alert, Button, HouseholdFields, Icon, List, PageHeading, RouterLink, RowLink],
  selector: 'og-household-edit',
  host: { class: 'og-ui' },
  styleUrl: './edit.scss',
  templateUrl: './edit.html',
})
export class Edit {
  private readonly route = inject(ActivatedRoute);
  private readonly params = toSignal(this.route.paramMap, { requireSync: true });
  private readonly router = inject(Router);
  private readonly api = inject(FAMILY);
  private readonly lifetime = inject(DestroyRef);
  private readonly injector = inject(Injector);
  private readonly alert = viewChild<ElementRef<HTMLElement>>('summary');
  protected readonly fields = viewChild(HouseholdFields);
  // Each edit starts with the server snapshot. Other answers never include unsaved input.
  protected readonly household = this.api.state()!;
  protected readonly group: EditGroup = this.route.snapshot.data['group'];
  protected readonly shortcut = this.childShortcut();
  protected readonly childIndex = computed(() => Number(this.params().get('child') ?? 1));
  private readonly child = computed(
    () =>
      this.household.steps.find((step) => step.key === 'child' + this.childIndex() + '-name')
        ?.values?.[0],
  );
  protected readonly heading = computed(() =>
    this.group === 'child-name' ? this.child() + '’s name' : sections[this.group],
  );
  protected readonly lead = computed(() =>
    this.group === 'child-name'
      ? `What we call ${this.child()} in picks and reminders. Nothing else about ${this.child()} changes.`
      : leads[this.group],
  );
  protected readonly otherHeading = computed(() =>
    this.group === 'child-name' ? this.child() + '’s other answers' : 'Your other answers',
  );
  protected readonly others = computed(() =>
    this.group === 'child-name'
      ? childShortcuts(this.household, this.childIndex())
      : householdAnswers(this.household)
          .flatMap((group) => group.rows)
          .filter((row) => row.label !== this.heading()),
  );
  protected readonly saving = signal(false);
  protected readonly errors = signal<Record<string, string[]>>({});
  private readonly failure = signal('');
  protected readonly message = computed(() =>
    Object.keys(this.errors()).length ? 'Some answers need another look.' : this.failure(),
  );
  protected readonly disabled = computed(() => {
    const fields = this.fields();
    return !fields?.valid() || fields.locating() || this.saving();
  });

  private childShortcut() {
    if (this.group !== 'children') return '';
    const focus = this.route.snapshot.queryParamMap.get('focus') ?? '';
    if (focus === 'add') return focus;
    const index = /^(?:age|interests)-([1-9]|10)$/.exec(focus)?.[1];
    return index && this.household.steps.some((step) => step.key === 'child' + index + '-name')
      ? focus
      : '';
  }

  protected cancel() {
    if (!this.saving()) void this.router.navigateByUrl('/household', { replaceUrl: true });
  }

  protected async save(event: Event) {
    event.preventDefault();
    const fields = this.fields();
    if (!fields || this.disabled()) return;
    this.failure.set('');
    this.errors.set({});
    this.saving.set(true);
    const key = this.group === 'child-name' ? 'children' : this.group;
    try {
      const state = await this.api.save(key, fields.answer(), true);
      this.clearSavedDrafts(key, state);
      if (this.lifetime.destroyed) return;
      if (state.next) {
        await this.router.navigate(['/household/edit', state.next], { replaceUrl: true });
      } else {
        await this.router.navigateByUrl('/household', {
          replaceUrl: true,
          info: 'household-saved',
        });
      }
    } catch (error) {
      if (this.lifetime.destroyed) return;
      const problem = error instanceof HttpErrorResponse ? error.error : null;
      if (problem?.errors && Object.keys(problem.errors).length) {
        this.errors.set(problem.errors);
      } else {
        this.failure.set(problem?.detail || 'Couldn’t save. Please try again.');
      }
      afterNextRender(() => this.alert()?.nativeElement.focus(), { injector: this.injector });
    } finally {
      this.saving.set(false);
    }
  }

  /** A saved group supersedes drafts from the older individual setup links. */
  private clearSavedDrafts(key: Section, state: Household) {
    const group = {
      about: /^(about|name|home)$/,
      partner: /^partner-/,
      children: /^child\d+-/,
      location: /^location$/,
      faith: /^faith$/,
      driving: /^(cars|travel)$/,
    }[key];
    const relevant = new Set(state.steps.map((step) => step.key));
    for (const item of Object.keys(sessionStorage)) {
      const step = /^draft\.(?:edit\.)?(.+)$/.exec(item)?.[1];
      if (step && (group.test(step) || (/^(partner-|child\d+-)/.test(step) && !relevant.has(step))))
        sessionStorage.removeItem(item);
    }
  }
}
