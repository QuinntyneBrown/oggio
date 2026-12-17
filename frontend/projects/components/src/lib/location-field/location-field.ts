import {
  afterRenderEffect,
  Component,
  ElementRef,
  inject,
  input,
  model,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Button } from '../button/button';
import { Divider } from '../divider/divider';
import { FormField } from '../form-field/form-field';
import { Icon } from '../icon/icon';
import { StatusPill } from '../status-pill/status-pill';
import { TextField } from '../text-field/text-field';
import { uniqueId } from '../unique-id';

/**
 * Where a family lives: a place to type, or the device's own location beside it. The page asks the
 * device and passes on what it said. Typing is an answer too, so a page ends its request when
 * `placeChange` fires. Focus follows the device's answer, because the button it came from is gone
 * or has not helped.
 */
@Component({
  styleUrl: './location-field.scss',
  selector: 'og-location-field',
  host: { class: 'og-ui' },
  imports: [Button, Divider, FormField, Icon, StatusPill, TextField],
  templateUrl: './location-field.html',
})
export class LocationField {
  readonly place = model('');
  /** What is wrong with the typed place. */
  readonly error = input('');
  /** A location is saved. It is never shown, only said. */
  readonly saved = input(false);
  /** False when the device cannot say where it is, so only the field is offered. */
  readonly device = input(true);
  readonly locating = input(false);
  /** The nearest place to the device, once it is found. */
  readonly found = input('');
  /** What to do instead when the device did not help. */
  readonly note = input('');
  readonly disabled = input(false);
  readonly locate = output<void>();

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly pill = viewChild(StatusPill);
  private readonly field = viewChild.required(TextField);
  private readonly advice = viewChild<ElementRef<HTMLElement>>('advice');
  protected readonly noteId = uniqueId();
  /** The device's answer, for someone whose focus stays where it is. */
  protected readonly news = signal('');

  constructor() {
    let asked = false;
    afterRenderEffect(() => {
      const locating = this.locating();
      if (locating) this.news.set('');
      else if (asked) this.follow();
      asked = locating;
    });
  }

  private follow() {
    const { activeElement: active, body } = this.host.nativeElement.ownerDocument;
    const pill = this.pill();
    // Someone who has moved on, such as to the field or to Back, stays there.
    if (active !== body && !active?.matches(':disabled')) {
      if (pill) this.news.set('Found you near ' + this.found());
      return;
    }
    if (pill) return pill.focus();
    this.field().focus();
    // At high zoom the advice can be a screen away from the field.
    this.advice()?.nativeElement.scrollIntoView?.({ block: 'nearest' });
  }
}
