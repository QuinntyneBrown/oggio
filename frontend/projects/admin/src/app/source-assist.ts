import { Component, DestroyRef, effect, inject, input, output, signal } from '@angular/core';
import { Button, Icon } from '@oggio/components';
import type { Mapping, Preview } from './jobs-api';
import { availability, suggest, type Suggestion } from './source-ai';

/** Suggests settings with a model on the owner's own device (L2-356 criterion 5). */
@Component({
  selector: 'og-source-assist',
  imports: [Button, Icon],
  styleUrl: './source-assist.scss',
  template: `
    <section aria-labelledby="assist">
      <div class="top">
        <h3 id="assist">Suggest settings</h3>
        <fieldset>
          <legend class="sr-only">Suggest with</legend>
          @for (name of providers; track name) {
            <label
              ><input
                type="radio"
                name="provider"
                [checked]="provider() === name"
                (change)="choose(name)"
              />{{ name }}</label
            >
          }
        </fieldset>
      </div>
      <p class="private"><og-icon name="lock" />Runs on this device. Nothing is sent anywhere.</p>
      @if (provider() === 'Gemma') {
        <label class="file"
          >Local Gemma model<input
            #model
            type="file"
            accept=".task,.bin"
            (change)="cancel(); file.set(model.files?.[0])"
        /></label>
      }
      <p>{{ available() }}</p>
      <label class="agree"
        ><input
          #allow
          type="checkbox"
          [checked]="consent()"
          (change)="consent.set(allow.checked); cancel()"
        />Allow local model loading and inference on the events’ dates, prices and ages.
        @if (provider() !== 'Gemma') {
          Chrome may download several GB first.
        }
      </label>
      @if (working()) {
        <og-button variant="secondary" (activated)="cancel()">Cancel suggestion</og-button>
      } @else {
        <og-button
          variant="secondary"
          [disabled]="!consent() || (provider() === 'Gemma' && !file())"
          (activated)="ask()"
          ><og-icon name="sparkles" />Suggest settings</og-button
        >
      }
      <p role="status">{{ progress() }}</p>
      @if (proposal(); as x) {
        <dl>
          <div>
            <dt>Time zone</dt>
            <dd>{{ x.zone === 'unknown' ? 'Not sure' : x.zone }}</dd>
          </div>
          <div>
            <dt>Venue</dt>
            <dd>{{ preview().venues[x.venueIndex] ?? 'Not sure' }}</dd>
          </div>
          <div>
            <dt>Confidence</dt>
            <dd>{{ x.confidence }}</dd>
          </div>
          <div>
            <dt>Nothing found for</dt>
            <dd>{{ x.missing.join(', ') || 'None' }}</dd>
          </div>
        </dl>
        <og-button (activated)="accept(x)">Use suggested settings</og-button>
      }
    </section>
  `,
})
export class SourceAssist {
  readonly preview = input.required<Preview>();
  readonly accepted = output<Partial<Mapping>>();
  protected readonly providers = ['Gemini Nano', 'Gemma'];
  protected readonly provider = signal('Gemini Nano');
  protected readonly available = signal('');
  protected readonly file = signal<File | undefined>(undefined);
  protected readonly consent = signal(false);
  protected readonly progress = signal('');
  protected readonly working = signal(false);
  protected readonly proposal = signal<Suggestion | null>(null);
  private active?: AbortController;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.cancel());
    // A suggestion belongs to the read it was made from.
    effect(() => {
      this.preview();
      this.cancel();
    });
    void this.check();
  }
  protected choose(name: string) {
    this.cancel();
    this.provider.set(name);
    this.consent.set(false);
    void this.check();
  }
  private async check() {
    const provider = this.provider();
    this.available.set('Checking this device…');
    const state = await availability(provider).catch(() => 'unavailable');
    if (this.provider() !== provider) return;
    this.available.set(
      {
        available: 'Ready to use.',
        downloadable: 'Chrome downloads it the first time.',
        downloading: 'Chrome is downloading it.',
        unavailable: `${provider} isn’t available in this browser.`,
      }[state] ?? state,
    );
  }
  protected cancel() {
    this.active?.abort();
    this.active = undefined;
    this.working.set(false);
    this.proposal.set(null);
    this.progress.set('');
  }
  protected async ask() {
    if (!this.consent() || this.working()) return;
    this.cancel();
    const controller = (this.active = new AbortController());
    this.working.set(true);
    this.progress.set('Preparing the model…');
    try {
      const result = await suggest(
        this.preview(),
        this.provider(),
        this.file(),
        controller.signal,
        (text) => {
          if (!controller.signal.aborted) this.progress.set(text);
        },
      );
      if (controller.signal.aborted) return;
      this.proposal.set(result);
      this.progress.set('Check this against the publisher’s page before you use it.');
    } catch {
      if (!controller.signal.aborted)
        this.progress.set('No valid suggestion. Try again, or fill in the settings yourself.');
    } finally {
      if (this.active === controller) this.working.set(false);
    }
  }
  protected accept(x: Suggestion) {
    const venue = this.preview().venues[x.venueIndex];
    this.cancel();
    this.accepted.emit({
      ...(x.zone === 'unknown' ? {} : { zone: x.zone }),
      ...(venue ? { venue } : {}),
    });
  }
}
