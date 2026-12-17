import {
  Component,
  computed,
  ElementRef,
  inject,
  InjectionToken,
  input,
  linkedSignal,
  model,
  output,
  signal,
} from '@angular/core';
import type { NotInterestedReason, NotInterestedReasons } from '@oggio/api';
import { Alert } from '../alert/alert';
import { Button } from '../button/button';
import { Dialog } from '../dialog/dialog';
import { Icon } from '../icon/icon';
import { uniqueId } from '../unique-id';

/** Opens the one "Not interested" sheet of the page. Present only for a household (L2-311). */
export interface NotInterestedOpener {
  open(eventId: string, returnFocus: HTMLElement): void;
}
export const NOT_INTERESTED = new InjectionToken<NotInterestedOpener>('NOT_INTERESTED');

/**
 * The "Not interested" control: a ⋯ button on a card, the same over its photo, or a labelled button on a page.
 * It renders nothing where no household can hide events, such as Explore.
 */
@Component({
  selector: 'og-not-interested',
  imports: [Button, Icon],
  host: { class: 'og-ui', '[class.label]': "variant() === 'label'" },
  styleUrl: './not-interested.scss',
  template: `
    @if (opener) {
      @if (variant() === 'label') {
        <og-button
          variant="ghost"
          size="sm"
          [label]="'Not interested: ' + title()"
          (activated)="openFromFocus()"
          ><og-icon name="eye-off" />Not interested</og-button
        >
      } @else {
        <button
          type="button"
          class="dots"
          [class.dots--overlay]="variant() === 'overlay'"
          [attr.aria-label]="'Not interested: ' + title()"
          title="Not interested"
          (click)="open($event)"
        >
          <og-icon name="more" />
        </button>
      }
    }
  `,
})
export class NotInterestedButton {
  readonly eventId = input.required<string>();
  readonly title = input.required<string>();
  readonly variant = input<'icon' | 'overlay' | 'label'>('icon');
  protected readonly opener = inject(NOT_INTERESTED, { optional: true });
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  protected open(event: MouseEvent) {
    event.stopPropagation();
    this.opener?.open(this.eventId(), event.currentTarget as HTMLElement);
  }

  /** Focus returns to the labelled button, which Safari does not focus on click. */
  protected openFromFocus() {
    const host = this.host.nativeElement;
    const button = host.querySelector('button') ?? host;
    this.opener?.open(this.eventId(), button);
  }
}

/** The sheet that asks why, and hides the event (L2-311). */
@Component({
  selector: 'og-not-interested-sheet',
  imports: [Alert, Button, Dialog],
  host: { class: 'og-ui' },
  styleUrl: './not-interested.scss',
  templateUrl: './not-interested-sheet.html',
})
export class NotInterestedSheet {
  readonly open = model(false);
  /** Undefined while the reasons load. */
  readonly reasons = input<NotInterestedReasons | undefined>(undefined);
  readonly busy = input(false);
  readonly error = input('');
  readonly hide = output<NotInterestedReason>();
  protected readonly name = 'reason-' + uniqueId();
  protected readonly chosen = linkedSignal<NotInterestedReasons | undefined, NotInterestedReason>({
    source: this.reasons,
    computation: () => 'once',
  });
  protected readonly when = computed(() => {
    const start = this.reasons()?.start;
    if (!start) return this.reasons()?.venue ?? '';
    const [date, time] = start.split('T');
    const [hour, minute] = time.split(':').map(Number);
    const day = new Intl.DateTimeFormat('en-CA', {
      weekday: 'short',
      month: 'short',
      day: 'numeric',
      timeZone: 'UTC',
    }).format(Date.parse(date));
    return `${day} · ${hour % 12 || 12}:${String(minute).padStart(2, '0')} ${hour < 12 ? 'AM' : 'PM'}`;
  });
  protected readonly image = signal(true);
}
