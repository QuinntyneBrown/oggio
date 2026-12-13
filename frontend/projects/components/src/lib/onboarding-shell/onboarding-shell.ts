import {
  Component,
  input,
  output,
  computed,
  viewChild,
  ElementRef,
  afterRenderEffect,
} from '@angular/core';
import { BrandMark } from '../brand-mark/brand-mark';
import { Stepper } from '../stepper/stepper';
import { Icon } from '../icon/icon';

@Component({
  styleUrl: './onboarding-shell.scss',
  selector: 'og-onboarding-shell',
  host: { class: 'og-ui' },
  imports: [BrandMark, Stepper, Icon],
  templateUrl: './onboarding-shell.html',
})
export class OnboardingShell {
  readonly steps = input.required<readonly string[]>();
  readonly current = input(0);
  readonly question = input.required<string>();
  readonly lead = input('');
  readonly heading = input('Getting started');
  readonly back = input(true);
  readonly previous = output<void>();
  protected progress = computed(() =>
    Math.min(100, Math.round(((this.current() + 1) * 100) / Math.max(this.steps().length, 1))),
  );
  private title = viewChild.required<ElementRef<HTMLElement>>('title');
  constructor() {
    afterRenderEffect(() => {
      this.question();
      this.title().nativeElement.focus();
    });
  }
}
