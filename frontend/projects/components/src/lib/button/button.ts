import { viewChild, ElementRef, Component, input, output } from '@angular/core';

@Component({
  styleUrl: './button.scss',
  selector: 'og-button',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './button.html',
})
export class Button {
  readonly variant = input<
    | 'primary'
    | 'accent'
    | 'secondary'
    | 'ghost'
    | 'link'
    | 'danger'
    | 'danger-quiet'
    | 'tile'
    | 'google'
  >('primary');
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  readonly block = input(false);
  readonly iconOnly = input(false);
  private readonly native = viewChild.required<ElementRef<HTMLButtonElement>>('native');
  focus() {
    this.native().nativeElement.focus();
  }
  readonly expanded = input<boolean | null>(null);
  /** The id of the region this button shows or hides, for `aria-controls`. */
  readonly controls = input('');
  readonly menu = input(false);
  readonly label = input('');
  readonly describedBy = input('');
  readonly disabled = input(false);
  readonly loading = input(false);
  /** Keep a busy action in the tab order when its status is announced in place. */
  readonly keepFocus = input(false);
  /** Offered but not usable now: it stays in the tab order so its description is read. */
  readonly inactive = input(false);
  readonly submit = input(false);
  readonly activated = output<void>();
}
