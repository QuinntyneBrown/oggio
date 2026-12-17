import {
  Component,
  DestroyRef,
  type ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Button } from '@oggio/components';
import { compile, keys, QueryError } from './event-query';

interface LocalSession {
  prompt(
    text: string,
    options: { signal: AbortSignal; responseConstraint: typeof querySchema },
  ): Promise<string>;
  destroy(): void;
}
const english = [{ type: 'text', languages: ['en'] }] as const;
const textSession = {
  expectedInputs: english,
  expectedOutputs: english,
  samplingMode: 'most-predictable',
} as const;

interface LocalModel {
  availability(options: typeof textSession): Promise<string>;
  create(
    options: typeof textSession & {
      monitor: (target: EventTarget) => void;
      signal: AbortSignal;
      initialPrompts: { role: 'system'; content: string }[];
    },
  ): Promise<LocalSession>;
}

const querySchema = {
  type: 'object',
  additionalProperties: false,
  required: ['query'],
  properties: { query: { type: 'string' } },
};

const grammar = [
  'Translate the user request into an event query. Keep every requested condition. Output JSON with one query string.',
  'Fields: ' + keys.join(', ') + '.',
  'Use =, !=, <, <=, >, >=, ~ for text contains, IN ("one", "two"), AND, OR, NOT, parentheses, optional FROM "postal code" to measure drives from it, optional ORDER BY field ASC or DESC.',
  'Use double quotes for text, ISO dates and 24-hour HH:mm times. Use unquoted today. Free means price = 0. Verified means verified = true. For the sample family or household means eligible = true.',
  'Request: Free art or music for the sample household today after 2 pm within 20 minutes by car, latest first.',
  JSON.stringify({
    query:
      'date = today AND startTime > "14:00" AND price = 0 AND activity IN ("Art", "Music") AND driveMinutes <= 20 AND eligible = true ORDER BY startTime DESC',
  }),
  'Request: verified events in Ottawa under $20.',
  JSON.stringify({ query: 'verified = true AND city = "Ottawa" AND price < 20' }),
  'Request: events for the sample family.',
  JSON.stringify({ query: 'eligible = true' }),
].join('\n');

@Component({
  selector: 'og-ask-events',
  imports: [Button],
  template: `
    <label
      >Ask on this device
      <textarea
        #words
        rows="2"
        maxlength="1000"
        autocomplete="off"
        spellcheck="false"
        [placeholder]="example()"
        [value]="prompt()"
        (input)="prompt.set(words.value)"
        [disabled]="busy()"
      ></textarea>
    </label>
    <p class="small">
      Chrome processes your words on this device and may download its model. Review and apply the
      query yourself.
    </p>
    <div class="go">
      @if (busy()) {
        <og-button size="sm" variant="secondary" (activated)="cancel()">Cancel request</og-button>
      } @else {
        <og-button size="sm" [disabled]="!prompt().trim()" (activated)="ask()"
          >Suggest query</og-button
        >
      }
    </div>
    <p role="status">{{ message() }}</p>
  `,
  styles: `
    :host {
      display: grid;
      gap: 0.75rem;
      overflow-wrap: anywhere;
    }
    .go {
      justify-self: start;
    }
    textarea {
      display: block;
      width: 100%;
      color: inherit;
      font: inherit;
      background: var(--color-bg-surface);
      border: 1px solid var(--color-border-strong);
      border-radius: 0.75rem;
      padding: 0.75rem;
    }
  `,
})
export class AskEvents {
  readonly example = input('Free swimming or skating today after 4 PM');
  readonly instructions = input(grammar);
  readonly validate = input<(text: string) => unknown>(compile);
  readonly proposed = output<string>();
  protected readonly prompt = signal('');
  protected readonly busy = signal(false);
  protected readonly message = signal('');
  private request?: AbortController;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.request?.abort());
  }

  /** Put an example in the field, ready to change or send. */
  use(words: string) {
    if (this.busy()) return;
    this.prompt.set(words);
    this.field().nativeElement.focus();
  }
  private readonly field = viewChild.required<ElementRef<HTMLTextAreaElement>>('words');

  protected cancel() {
    this.request?.abort();
    this.busy.set(false);
    this.fallback('Request cancelled.');
  }
  private fallback(reason: string) {
    this.message.set(reason + ' Filters and Query are still available.');
  }

  protected async ask() {
    const request = (this.request = new AbortController());
    const signal = request.signal;
    this.busy.set(true);
    this.message.set('Checking Chrome on this device…');
    let session: LocalSession | undefined;
    try {
      const model = (window as Window & { LanguageModel?: LocalModel }).LanguageModel;
      const availability = await model?.availability(textSession);
      signal.throwIfAborted();
      if (!model || !availability || availability === 'unavailable') {
        this.fallback('Ask is unavailable on this device.');
        return;
      }
      this.message.set(
        availability === 'available'
          ? 'Drafting a query…'
          : 'Waiting for Chrome to download the model…',
      );
      session = await model.create({
        ...textSession,
        signal,
        monitor: (target) => {
          target.addEventListener(
            'downloadprogress',
            (event) => {
              const loaded = (event as ProgressEvent).loaded;
              if (!signal.aborted && Number.isFinite(loaded)) {
                const percent = Math.round(Math.min(1, Math.max(0, loaded)) * 100);
                this.message.set(
                  percent === 100
                    ? 'Preparing the model…'
                    : 'Downloading Chrome’s model… ' + percent + '%',
                );
              }
            },
            { signal },
          );
        },
        initialPrompts: [{ role: 'system', content: this.instructions() }],
      });
      signal.throwIfAborted();
      this.message.set('Drafting a query…');
      const raw = await session.prompt('Request: ' + this.prompt().trim(), {
        signal,
        responseConstraint: querySchema,
      });
      signal.throwIfAborted();
      const response: unknown = JSON.parse(raw);
      if (
        !response ||
        typeof response !== 'object' ||
        !('query' in response) ||
        typeof response.query !== 'string' ||
        !response.query.trim() ||
        Object.keys(response).length !== 1
      ) {
        throw new Error('Invalid event query response');
      }
      const text = response.query.trim();
      this.validate()(text);
      this.proposed.emit(text);
    } catch (error) {
      if (signal.aborted) return;
      this.fallback(
        error instanceof QueryError
          ? 'Check the suggestion. ' + error.message
          : error instanceof DOMException && error.name === 'NotAllowedError'
            ? 'Permission declined.'
            : 'Chrome couldn’t suggest a query.',
      );
    } finally {
      if (this.request === request) this.busy.set(false);
      request.abort();
      session?.destroy();
    }
  }
}
