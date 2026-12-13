import { Component, input } from '@angular/core';
import { Illustration } from '../illustration/illustration';
import { BrandMark } from '../brand-mark/brand-mark';

@Component({
  styleUrl: './welcome-screen.scss',
  selector: 'og-welcome-screen',
  host: { class: 'og-ui' },
  imports: [Illustration, BrandMark],
  templateUrl: './welcome-screen.html',
})
export class WelcomeScreen {
  readonly heading = input('One good thing to do today, picked for your family.');
  readonly lead = input(
    'Answer a few questions once. Each morning we check what’s on nearby and keep only what fits your people and your plans.',
  );
  readonly note = input('');
}
