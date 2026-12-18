import { HttpErrorResponse } from '@angular/common/http';
import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  signal,
  viewChildren,
} from '@angular/core';
import { Alert, Button, FormField, Icon, Textarea, TextField } from '@oggio/components';
import { AdminApi } from './admin-api';
import type { GeneratedOption } from './models';

const failed = 'Couldn’t generate an image. Try again.';

/**
 * Describe a picture, get two options from Nano Banana, pick one, change it with a short instruction,
 * then use it (L2-363). The server makes the pictures. This panel only shows them.
 */
@Component({
  selector: 'og-generate-image',
  imports: [Alert, Button, FormField, Icon, Textarea, TextField],
  styleUrl: './generate-image.scss',
  template: `
    <og-form-field label="Describe the image" [counter]="hero() ? '21:9' : '4:3'" [help]="help()">
      <og-textarea [(value)]="prompt" [rows]="3" [maxLength]="1000" [readonly]="busy()" />
    </og-form-field>
    @if (!options().length && state() !== 'generating') {
      <og-button variant="accent" size="sm" [disabled]="!prompt().trim()" (activated)="generate()"
        ><og-icon name="sparkles" /> Generate</og-button
      >
    }
    @if (refused()) {
      <og-alert tone="danger" heading="Nano Banana wouldn’t make this one"
        >The prompt may ask for a logo or a real person. Describe the scene instead, then try
        again.</og-alert
      >
    }
    @if (problem()) {
      <og-alert tone="danger">{{ problem() }}</og-alert>
    }
    @if (state() === 'generating' || options().length) {
      <ul class="options" [class.wide]="hero()" aria-label="Options">
        @for (slot of slots(); track $index) {
          @let waiting =
            state() === 'generating' || (state() === 'changing' && $index === picked());
          @let on = !waiting && !!slot && $index === picked();
          <li>
            <button
              #option
              type="button"
              [disabled]="busy() || !slot"
              [attr.aria-pressed]="on"
              [attr.aria-label]="'Option ' + ($index + 1)"
              (click)="picked.set($index)"
            >
              @if (waiting) {
                <span class="pulse"></span>
              } @else if (slot) {
                <img [src]="slot.src" alt="" />
              }
              @if (on) {
                <span class="tick"><og-icon name="check" /></span>
              }
            </button>
          </li>
        }
      </ul>
      <p class="status">
        <span role="status">{{ status() }}</span>
        @if (state() === 'generating' || state() === 'changing') {
          <span aria-hidden="true"> {{ elapsed() }}s</span>
        }
      </p>
    }
    @if (options().length) {
      <form (submit)="$event.preventDefault(); change()">
        <og-text-field
          label="Change something"
          placeholder="Change something, e.g. warmer light"
          size="sm"
          icon="sparkles"
          [(value)]="instruction"
          [maxLength]="200"
          [readonly]="busy()"
          autocomplete="off"
        />
        <og-button
          variant="secondary"
          size="sm"
          [submit]="true"
          [loading]="state() === 'changing'"
          [disabled]="busy() || !instruction().trim()"
          >Apply</og-button
        >
      </form>
      <div class="actions">
        <og-button
          size="sm"
          [loading]="state() === 'using'"
          [disabled]="busy()"
          (activated)="useIt()"
          >{{ useLabel() }}</og-button
        >
        <og-button variant="ghost" size="sm" [disabled]="busy()" (activated)="generate()"
          ><og-icon name="refresh" /> New options</og-button
        >
      </div>
    }
    <p class="note">
      Made by
      {{
        hero() ? 'Nano Banana Pro (Gemini 3 Pro Image)' : 'Nano Banana (Gemini 2.5 Flash Image)'
      }}
      through Oggio’s server. Images carry Google’s SynthID watermark and are marked “Illustration”
      on {{ hero() ? 'the collection’s' : (page() ?? 'the event’s') }} page.
    </p>
  `,
})
export class GenerateImage {
  private readonly api = inject(AdminApi);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly tiles = viewChildren<ElementRef<HTMLElement>>('option');
  readonly kind = input.required<'event' | 'hero'>();
  /** The prompt drafted from the event or the collection. */
  readonly draft = input.required<string>();
  readonly useLabel = input.required<string>();
  /** Whose page labels the picture "Illustration", when it is not an event's (L2-388). */
  readonly page = input<string | null>(null);
  /** Puts the picked option where it belongs. When it fails, the options stay. */
  readonly use = input.required<(option: GeneratedOption) => Promise<void>>();
  protected readonly hero = computed(() => this.kind() === 'hero');
  protected readonly prompt = linkedSignal(() => this.draft());
  protected readonly state = signal<'idle' | 'generating' | 'changing' | 'using'>('idle');
  protected readonly busy = computed(() => this.state() !== 'idle');
  protected readonly options = signal<GeneratedOption[]>([]);
  protected readonly picked = signal(0);
  protected readonly instruction = signal('');
  protected readonly elapsed = signal(0);
  protected readonly refused = signal(false);
  protected readonly problem = signal('');
  protected readonly help = computed(
    () =>
      `Drafted from the ${this.hero() ? 'collection' : 'event'}. Say who’s in it, where, the light and the mood. No logos or real people.`,
  );
  /** Two places while the first pictures are made, then one for each that came back. */
  protected readonly slots = computed<(GeneratedOption | null)[]>(() =>
    this.state() === 'generating' ? [null, null] : this.options(),
  );
  protected readonly status = computed(() => {
    if (this.state() === 'generating') return 'Generating two options…';
    if (this.state() === 'changing') return `Changing option ${this.picked() + 1}…`;
    return this.options().length === 1
      ? 'One option came back. You can change it with a short instruction before using it.'
      : 'Pick one. You can change it with a short instruction before using it.';
  });
  private clock?: ReturnType<typeof setInterval>;

  constructor() {
    inject(DestroyRef).onDestroy(() => clearInterval(this.clock));
  }

  protected generate() {
    return this.work('generating', async () => {
      this.options.set([]);
      const made = await this.api.generate(this.kind(), this.prompt().trim());
      this.options.set(made);
      this.picked.set(0);
      this.focus(() => this.tiles()[0]?.nativeElement);
    });
  }
  protected change() {
    const at = this.picked();
    const option = this.options()[at];
    const instruction = this.instruction().trim();
    if (!option || !instruction) return;
    return this.work('changing', async () => {
      const made = await this.api.changeGenerated(option.id, instruction);
      this.options.update((all) => all.map((one, index) => (index === at ? made : one)));
      this.instruction.set('');
      this.focus(() => this.tiles()[at]?.nativeElement);
    });
  }
  protected useIt() {
    const option = this.options()[this.picked()];
    if (!option) return;
    return this.work('using', () => this.use()(option));
  }

  // One request at a time, with the seconds counted while the model works.
  private async work(state: 'generating' | 'changing' | 'using', task: () => Promise<void>) {
    if (this.busy()) return;
    this.refused.set(false);
    this.problem.set('');
    this.elapsed.set(0);
    this.state.set(state);
    this.clock = setInterval(() => this.elapsed.update((seconds) => seconds + 1), 1000);
    try {
      await task();
    } catch (error) {
      const status = error instanceof HttpErrorResponse ? error.status : 0;
      const detail = (error as HttpErrorResponse).error?.detail;
      // The drafts behind these options are gone, so they cannot be used or changed.
      if (status === 409) this.options.set([]);
      if (status === 422) this.refused.set(true);
      else
        this.problem.set(
          [400, 409, 429, 503].includes(status) && typeof detail === 'string' ? detail : failed,
        );
      if (!this.options().length)
        this.focus(() => this.host.nativeElement.querySelector('textarea'));
    } finally {
      clearInterval(this.clock);
      this.state.set('idle');
    }
  }
  private focus(target: () => HTMLElement | null | undefined) {
    afterNextRender(() => target()?.focus(), { injector: this.injector });
  }
}
