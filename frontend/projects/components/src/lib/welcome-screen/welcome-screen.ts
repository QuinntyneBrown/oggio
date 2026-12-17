import { Component, input } from '@angular/core';
import { Destination } from '../destination';
import { Illustration } from '../illustration/illustration';
import { BrandMark } from '../brand-mark/brand-mark';
import { PageHeading } from '../page-heading/page-heading';

@Component({
  styleUrl: './welcome-screen.scss',
  selector: 'og-welcome-screen',
  host: { class: 'og-ui' },
  imports: [Destination, Illustration, BrandMark, PageHeading],
  templateUrl: './welcome-screen.html',
})
export class WelcomeScreen {
  readonly heading = input('One good thing to do today, picked for your family.');
  readonly lead = input(
    "Answer a few questions once. Each morning we check what's on nearby and keep only what fits your people and your plans.",
  );
  /** The end of the lead, when it leads somewhere. A full stop follows it. */
  readonly leadLink = input<{ words: string; href: string }>();
  readonly resume = input<{ heading: string; question: string }>();
  readonly note = input('');
}
