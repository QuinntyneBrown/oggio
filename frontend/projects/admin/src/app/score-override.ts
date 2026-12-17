import {
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  model,
  output,
  signal,
  untracked,
} from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import {
  Alert,
  Button,
  Dialog,
  FormField,
  Icon,
  ScoreMark,
  Slider,
  TextField,
  Textarea,
  scoreVerdict,
} from '@oggio/components';
import { AdminApi } from './admin-api';
import type { ScorePage } from './models';

/** A new public number with the reason families read beside it (L2-130). */
@Component({
  selector: 'og-score-override',
  imports: [Alert, Button, Dialog, FormField, Icon, ScoreMark, Slider, Textarea, TextField],
  templateUrl: './score-override.html',
  styleUrl: './score-override.scss',
})
export class ScoreOverride {
  readonly open = model(false);
  readonly page = input.required<ScorePage>();
  readonly saved = output<ScorePage>();
  /** Someone else decided first. */
  readonly stale = output<void>();
  private readonly api = inject(AdminApi);
  /** Each opening starts from the override, else the engine's score, else 70. */
  protected readonly number = linkedSignal(() => {
    this.open();
    return untracked(() => {
      const page = this.page();
      return (page.overridden ? page.number : page.engineNumber) ?? 70;
    });
  });
  protected readonly typed = linkedSignal(() => String(this.number()));
  protected readonly reason = linkedSignal(() => {
    this.open();
    return untracked(() => this.page().note?.reason ?? '');
  });
  protected readonly short = linkedSignal(() => (this.open(), false));
  protected readonly failed = linkedSignal(() => (this.open(), false));
  protected readonly busy = signal(false);
  protected readonly valid = computed(() => /^(100|[1-9]?\d)$/.test(this.typed()));
  protected readonly verdict = computed(() => scoreVerdict(this.number()).verdict);

  protected type(value: string) {
    this.typed.set(value);
    if (this.valid()) this.number.set(Number(value));
  }

  protected async save() {
    const reason = this.reason().trim();
    this.failed.set(false);
    this.short.set(reason.length < 20);
    if (this.short() || this.busy()) return;
    this.busy.set(true);
    try {
      const page = await this.api.override(this.page().event.id, {
        number: this.number(),
        reason,
        version: this.page().version,
      });
      this.open.set(false);
      this.saved.emit(page);
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 409) {
        this.open.set(false);
        this.stale.emit();
      } else this.failed.set(true);
    } finally {
      this.busy.set(false);
    }
  }
}
