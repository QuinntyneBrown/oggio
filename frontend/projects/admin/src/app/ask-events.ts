import { Component, DestroyRef, inject, output, signal } from '@angular/core';
import { Button } from '@oggio/components';
import { compile, keys, QueryError } from './event-query';

interface LocalSession {
  prompt(text: string, options: { signal: AbortSignal }): Promise<string>;
  destroy(): void;
}
const english = [{ type: 'text', languages: ['en'] }] as const;
const textSession = { expectedInputs: english, expectedOutputs: english };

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

const grammar = [
  'Translate the request into one event query. Return only the query, no Markdown or explanations.',
  'Fields: ' + keys.join(', ') + '.',
  'Use =, !=, <, <=, >, >=, ~ for text contains, IN ("one", "two"), AND, OR, NOT, parentheses, optional ORDER BY field ASC or DESC.',
  'Use double quotes for text, ISO dates and 24-hour HH:mm times. Today is the unquoted date today.',
  'Price is numeric CAD, free means price = 0. Distance is km. Drive minutes, ages and score are numbers. Unknown is null.',
  'Use verified and eligible with true or false. For the sample family use eligible = true. Activities are interests.',
  'Example: date = today AND activity IN ("Art", "Music") AND startTime > "14:00" AND driveMinutes <= 20 ORDER BY startTime ASC',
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
        placeholder="Free swimming or skating today after 4 PM"
        (input)="prompt.set(words.value)"
        [disabled]="busy()"
      ></textarea>
    </label>
    <p class="small">
      Chrome processes your words on this device and may download its model. Review and apply the
      query yourself.
    </p>
    @if (busy()) {
      <og-button variant="secondary" (activated)="cancel()">Cancel request</og-button>
    } @else {
      <og-button size="sm" [disabled]="!prompt().trim()" (activated)="ask()"
        >Suggest query</og-button
      >
    }
    <p role="status">{{ message() }}</p>
  `,
  styles: `
    :host {
      display: grid;
      gap: 0.75rem;
      overflow-wrap: anywhere;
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
  readonly proposed = output<string>();
  protected readonly prompt = signal('');
  protected readonly busy = signal(false);
  protected readonly message = signal('');
  private request?: AbortController;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.request?.abort());
  }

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
        initialPrompts: [{ role: 'system', content: grammar }],
      });
      signal.throwIfAborted();
      this.message.set('Drafting a query…');
      const text = (await session.prompt(this.prompt().trim(), { signal })).trim();
      signal.throwIfAborted();
      if (!text) throw new Error();
      compile(text);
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
