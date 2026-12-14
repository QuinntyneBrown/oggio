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
  readonly heading = input('Setting up your household');
  readonly number = input<number>();
  readonly total = input<number>();
  readonly back = input(true);
  readonly backDisabled = input(false);
  readonly backLabel = input('Back to the previous question');
  readonly previous = output<void>();
  protected progress = computed(() =>
    Math.max(
      6,
      ((this.number() ?? this.current() + 1) * 100) / ((this.total() ?? this.steps().length) + 1),
    ),
  );
  private title = viewChild.required<ElementRef<HTMLElement>>('title');
  constructor() {
    afterRenderEffect(() => {
      this.question();
      this.number();
      this.title().nativeElement.focus({ preventScroll: true });
    });
  }
}
