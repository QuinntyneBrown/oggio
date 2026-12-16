import { Directive, computed, inject, input, output, ElementRef } from '@angular/core';
import { FormField } from './form-field/form-field';
import type { IconName } from './icon/icon';
import { uniqueId } from './unique-id';
export interface Choice {
  icon?: IconName;
  value: string;
  label: string;
  disabled?: boolean;
  hint?: string;
}
@Directive()
export abstract class Control {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  protected readonly field = inject(FormField, { optional: true });
  readonly label = input('');
  readonly name = input('');
  readonly disabled = input(false);
  readonly required = input(false);
  readonly invalid = input(false);
  readonly touch = output<void>();
  protected readonly id = this.field?.controlId ?? uniqueId();
  protected readonly description = computed(() => this.field?.description() ?? null);
  protected readonly hasError = computed(() => this.invalid() || !!this.field?.error());
  focus() {
    this.host.nativeElement
      .querySelector<HTMLElement>('input:not(:disabled),select,textarea,button:not(:disabled)')
      ?.focus();
  }
}
