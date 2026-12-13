import { Component, input, output } from '@angular/core';
import { Button } from '../button/button';

@Component({
  styleUrl: './footer.scss',
  selector: 'og-footer',
  host: { class: 'og-ui' },
  imports: [Button],
  templateUrl: './footer.html',
})
export class Footer {
  readonly onboarding = input(false);
  readonly primary = input('Continue');
  readonly submit = input(false);
  readonly skip = input('');
  readonly disabled = input(false);
  readonly busy = input(false);
  readonly continued = output<void>();
  readonly skipped = output<void>();
}
