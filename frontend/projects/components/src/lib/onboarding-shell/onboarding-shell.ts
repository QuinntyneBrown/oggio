import {
  Component,
  input,
  output,
  computed,
  viewChild,
  ElementRef,
  afterRenderEffect,
} from '@angular/core';
import { Alert } from '../alert/alert';
import { BrandMark } from '../brand-mark/brand-mark';
import { AppearanceSwitch } from '../appearance/appearance-switch';
import { Stepper } from '../stepper/stepper';
import { Icon } from '../icon/icon';

@Component({
  styleUrls: ['./onboarding-shell.scss', './onboarding-shell-embedded.scss'],
  selector: 'og-onboarding-shell',
  host: { class: 'og-ui' },
  imports: [Alert, AppearanceSwitch, BrandMark, Stepper, Icon],
  templateUrl: './onboarding-shell.html',
})
export class OnboardingShell {
  readonly steps = input.required<readonly string[]>();
  readonly current = input(0);
  readonly question = input.required<string>();
  readonly lead = input('');
  readonly summary = input<{ heading: string; note?: string }>();
  readonly heading = input('Setting up your household');
  readonly number = input<number>();
  readonly total = input<number>();
  readonly back = input(true);
  readonly backDisabled = input(false);
  readonly backLabel = input('Back to the previous question');
  /**
   * An answer edited from Household: the page sits in the app shell, so the setup
   * panel and progress give way to the question and a side column from LG.
   */
  readonly embedded = input(false);
  readonly wide = input(false);
  readonly previous = output<void>();
  protected progress = computed(() =>
    Math.max(
      6,
      ((this.number() ?? this.current() + 1) * 100) / ((this.total() ?? this.steps().length) + 1),
    ),
  );
  private panes = viewChild.required<ElementRef<HTMLElement>>('panes');
  private title = viewChild.required<ElementRef<HTMLElement>>('title');
  constructor() {
    afterRenderEffect(() => {
      this.question();
      this.number();
      this.panes().nativeElement.scrollTop = 0;
      this.title().nativeElement.focus({ preventScroll: true });
    });
  }
}
