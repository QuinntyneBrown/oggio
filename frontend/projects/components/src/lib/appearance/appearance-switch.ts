import { Component, inject, input } from '@angular/core';
import { Icon, type IconName } from '../icon/icon';
import { uniqueId } from '../unique-id';
import { Appearance, type AppearanceChoice } from './appearance';

const OPTIONS: readonly {
  value: AppearanceChoice;
  label: string;
  tip: string;
  icon: IconName;
}[] = [
  { value: 'light', label: 'Light', tip: 'Light', icon: 'sun' },
  { value: 'dark', label: 'Dark', tip: 'Dark', icon: 'moon' },
  { value: 'system', label: 'Auto', tip: 'Match this device', icon: 'monitor' },
];

@Component({
  selector: 'og-appearance-switch',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './appearance-switch.html',
  styleUrl: './appearance-switch.scss',
})
export class AppearanceSwitch {
  /** Icons only, for the sidebar and the setup panel. */
  readonly compact = input(false);
  protected readonly appearance = inject(Appearance);
  protected readonly name = uniqueId();
  protected readonly options = OPTIONS;
}
