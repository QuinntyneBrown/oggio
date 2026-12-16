import {
  afterNextRender,
  Component,
  DOCUMENT,
  computed,
  inject,
  Injector,
  signal,
  viewChild,
} from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import {
  FAMILY,
  Notices,
  PlansClient,
  setupFailure,
  setupProgress,
  setupRoute,
  type Commitment,
} from '@oggio/api';
import {
  AddButton,
  Button,
  Dialog,
  EmptyState,
  Footer,
  Icon,
  InlineMessage,
  OnboardingShell,
  PageHeading,
  PlanForm,
  List,
  PlanRow,
  Toast,
  weekdays,
} from '@oggio/components';
import { SitterDate } from '../sitter-date/sitter-date';

type RequestAction = 'load' | 'save' | 'remove' | 'finish';

@Component({
  selector: 'og-plans',
  host: { class: 'og-ui' },
  imports: [
    NgTemplateOutlet,
    AddButton,
    Button,
    Dialog,
    EmptyState,
    Footer,
    Icon,
    InlineMessage,
    OnboardingShell,
    PageHeading,
    PlanForm,
    List,
    PlanRow,
    SitterDate,
    Toast,
  ],
  styleUrl: './plans.scss',
  templateUrl: './plans.html',
})
export class Plans {
  private readonly family = inject(FAMILY);
  private readonly notices = inject(Notices);
  private readonly api = inject(PlansClient);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly document = inject(DOCUMENT);
  private opener?: HTMLButtonElement;
  private readonly form = viewChild(PlanForm);
  private readonly addButton = viewChild<Button>('addButton');
  protected readonly setup = inject(ActivatedRoute).snapshot.data['step'] === 'commitments';
  protected readonly progress = computed(() => setupProgress(this.family.state(), 'commitments'));
  protected readonly names =
    this.family
      .state()
      ?.steps.filter((step) => step.key === 'name' || step.key.endsWith('-name'))
      .flatMap((step) => step.values ?? []) ?? [];

  private readonly plans = signal<Commitment[]>([]);
  protected readonly items = computed(() =>
    [...this.plans()].sort(
      (a, b) => weekdays.indexOf(a.day) - weekdays.indexOf(b.day) || a.start.localeCompare(b.start),
    ),
  );
  protected readonly full = computed(() => this.items().length >= 30);
  protected readonly loaded = signal(false);
  protected readonly pending = signal<RequestAction | undefined>(undefined);
  protected readonly busy = computed(() => !!this.pending());
  protected readonly failure = signal<ReturnType<typeof setupFailure> | undefined>(undefined);
  protected readonly error = signal('');
  protected readonly editing = signal(false);
  protected readonly confirming = signal(false);
  protected readonly draft = signal(this.blank());
  protected readonly original = computed(() =>
    this.plans().find((item) => item.id === this.draft().id),
  );
  protected readonly notice = signal<{ text: string; removed?: Commitment } | undefined>(undefined);

  constructor() {
    this.load();
  }

  private blank(): Commitment {
    return {
      id: '',
      name: '',
      day: 'Saturday',
      start: '10:00',
      end: '11:00',
      who: this.names[0] ?? 'Everyone',
      where: '',
    };
  }

  protected load() {
    void this.request(async () => {
      this.plans.set(await this.api.list());
      this.loaded.set(true);
      this.restoreDraft();
    }, 'load');
  }

  private restoreDraft() {
    const stored = sessionStorage.getItem('draft.plan');
    if (!stored) return;
    try {
      const draft: Commitment = JSON.parse(stored);
      const valid = Object.keys(this.blank()).every(
        (key) => typeof draft[key as keyof Commitment] === 'string',
      );
      const available = draft.id ? this.plans().some((item) => item.id === draft.id) : !this.full();
      if (valid && available) {
        if (!this.names.includes(draft.who) && draft.who !== 'Everyone')
          draft.who = this.blank().who;
        return this.edit(draft);
      }
    } catch {
      // A damaged draft must not prevent the saved plans from loading.
    }
    sessionStorage.removeItem('draft.plan');
  }

  private async request(work: () => Promise<void>, action: RequestAction = 'save') {
    if (this.busy()) return;
    this.pending.set(action);
    this.failure.set(undefined);
    this.error.set('');
    try {
      await work();
    } catch (e) {
      if (action === 'finish') {
        this.failure.set(setupFailure(e));
        return;
      }
      this.error.set(
        e instanceof HttpErrorResponse &&
          e.status === 400 &&
          typeof e.error?.detail === 'string' &&
          e.error.detail
          ? e.error.detail
          : "Couldn't update your plans. Please try again.",
      );
    } finally {
      this.pending.set(undefined);
    }
  }

  protected edit(plan = this.blank()) {
    // After Keep it the sheet reopens from the confirmation, so remember the original button.
    const active = this.document.activeElement;
    this.opener = active instanceof HTMLButtonElement ? active : undefined;
    this.failure.set(undefined);
    this.notice.set(undefined);
    this.error.set('');
    this.draft.set(plan);
    this.editing.set(true);
  }

  protected remember(draft: Commitment) {
    this.error.set('');
    this.draft.set(draft);
    sessionStorage.setItem('draft.plan', JSON.stringify(draft));
  }

  protected close() {
    this.error.set('');
    this.confirming.set(false);
    this.editing.set(false);
    const opener = this.opener;
    this.opener = undefined;
    afterNextRender(
      () => {
        if (opener?.isConnected && !opener.disabled) opener.focus();
        else this.addButton()?.focus();
      },
      { injector: this.injector },
    );
    sessionStorage.removeItem('draft.plan');
  }

  protected save(plan = this.draft()) {
    if (!plan.name.trim()) return;
    void this.request(async () => {
      const saved = await this.api.save(plan).catch((error) => {
        // If Undo fails, keep the exact details available for another attempt.
        if (!this.editing()) this.edit(plan);
        throw error;
      });
      this.plans.update((all) => [...all.filter((item) => item.id !== saved.id), saved]);
      this.close();
      if (!this.setup) {
        this.notices.pending = 'info';
        this.notice.set({
          text: `Plan ${plan.id ? 'changed' : 'added'}. Picks now work around ${saved.name}.`,
        });
      }
    });
  }

  protected cancelRemoval() {
    this.confirming.set(false);
    afterNextRender(() => this.form()?.focusRemove(), { injector: this.injector });
    this.error.set('');
  }

  protected remove() {
    const plan = this.original();
    if (!plan) return;
    if (!this.setup && !this.confirming()) {
      this.error.set('');
      this.confirming.set(true);
      return;
    }
    void this.request(async () => {
      await this.api.remove(plan.id);
      this.close();
      this.plans.update((all) => all.filter((item) => item.id !== plan.id));
      if (!this.setup) {
        this.notices.pending = 'info';
        this.notice.set({
          text: `${plan.name} removed. Picks can use that time again.`,
          removed: plan,
        });
      }
    }, 'remove');
  }

  protected undo(plan: Commitment) {
    this.notice.set(undefined);
    this.save({ ...plan, id: '' });
  }

  protected back() {
    void this.router.navigate(['/setup', this.progress().previous]);
  }

  protected finish() {
    void this.request(async () => {
      const state = await this.family.save('commitments', {});
      if (!state.next) this.notices.pending = 'success';
      sessionStorage.removeItem('draft.plan');
      await this.router.navigate(setupRoute(state));
    }, 'finish');
  }
}
