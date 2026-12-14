import type { SearchRequest } from './event-index';
import { addDays } from './intent';
import type { SearchEngine } from './search-engine';
import { calendarTools, CalendarToolbox, planSchema, type Suggestion } from './search-tools';

// Implementations ship text, response constraints and tool calls separately.
// This subset also covers browsers whose TypeScript DOM library predates the API.
interface Session {
  prompt(
    input: unknown,
    options: { signal: AbortSignal; responseConstraint?: object },
  ): Promise<unknown>;
  destroy(): void;
}
interface PromptBrowser {
  LanguageModel?: {
    availability(options: object): Promise<string>;
    create(options: object): Promise<Session>;
  };
  LanguageModelToolSuccess?: new (init: {
    callId: string;
    name: string;
    result: { type: 'text'; value: string }[];
  }) => unknown;
}
export type LocalAnswer =
  | { status: 'matched'; suggestion: Suggestion }
  | { status: 'unavailable' | 'unchanged' | 'interrupted' };

const text = { type: 'text', languages: ['en'] };
const plain = { expectedInputs: [text], expectedOutputs: [text] };
const native = {
  expectedInputs: [text, { type: 'tool-response' }],
  expectedOutputs: [text, { type: 'tool-call' }],
};
const instructions =
  'Help find activities. Convert the request to local search filters. Never invent events or use outside knowledge about listings. Preserve exclusions. Prefer a few specific keywords over broad topics. Use English. ';

function toolCalls(output: unknown) {
  if (!Array.isArray(output)) return [];
  const calls = output
    .filter((part) => part?.type === 'tool-call')
    .map(({ value }) => {
      if (
        !value ||
        typeof value.name !== 'string' ||
        typeof value.callId !== 'string' ||
        !value.callId ||
        value.callId.length > 128
      )
        throw new Error('Missing tool ID');
      return {
        name: value.name as string,
        callId: value.callId as string,
        args: value.arguments ?? ({} as unknown),
      };
    });
  if (calls.length > 4) throw new Error('Too many tool calls');
  return calls;
}

async function invoke(
  browser: PromptBrowser,
  engine: SearchEngine,
  request: SearchRequest,
  days: number,
  signal: AbortSignal,
): Promise<LocalAnswer> {
  const model = browser.LanguageModel;
  if (!model) return { status: 'unavailable' };
  const Success = browser.LanguageModelToolSuccess;
  const toolbox = new CalendarToolbox(engine, request, days, signal);
  const query = request.filters.query.trim().slice(0, 240);
  const period = { first: engine.first, last: addDays(engine.first, days - 1) };
  const available = async (options: object) => {
    try {
      return (await model.availability(options)) === 'available';
    } catch {
      return false;
    }
  };

  let supported = false;
  for (const useTools of Success ? [true, false] : [false]) {
    signal.throwIfAborted();
    const capabilities = useTools ? native : plain;
    if (!(await available(capabilities))) continue;
    signal.throwIfAborted();
    supported = true;
    const system =
      instructions +
      (useTools
        ? 'Use search_events first. You can inspect list_days or compare_events. For a daily plan, finish with plan_days. For other requests finish with prioritize_events. If empty try related search terms. Do not compose a reply.'
        : 'Provide JSON search filters. Topics and keywords are alternatives. Use empty arrays for unused fields. The app already handles dates, times, budget and distance.');
    let session: Session | undefined;
    const cleanup = () => {
      try {
        session?.destroy();
      } catch {
        /* The browser may already have released it. */
      }
      session = undefined;
    };
    try {
      session = await model.create({
        ...capabilities,
        signal,
        initialPrompts: [{ role: 'system', content: system }],
        ...(useTools ? { tools: calendarTools } : {}),
      });
      signal.throwIfAborted();
      signal.addEventListener('abort', cleanup, { once: true });
      if (useTools && Success) {
        let input: unknown = JSON.stringify({ query, period });
        const ids = new Set<string>();
        for (let turn = 0; turn < 4; turn++) {
          const calls = toolCalls(await session.prompt(input, { signal }));
          if (!calls.length) break;
          const content = [];
          for (const call of calls) {
            if (ids.has(call.callId)) throw new Error('Repeated tool ID');
            ids.add(call.callId);
            const result = await toolbox.run(call.name, call.args);
            const value = new Success({
              callId: call.callId,
              name: call.name,
              result: [{ type: 'text', value: JSON.stringify(result) }],
            });
            content.push({ type: 'tool-response', value });
          }
          if (toolbox.suggestion?.priority.length || toolbox.suggestion?.refinement.onePerDay)
            break;
          input = [{ role: 'user', content }];
        }
        // Some browsers accept unknown creation options and return plain text.
        if (!toolbox.suggestion) continue;
      } else {
        const counts = await toolbox.counts();
        const output = await session.prompt(JSON.stringify({ query, period, counts }), {
          signal,
          responseConstraint: planSchema,
        });
        if (typeof output !== 'string' || output.length > 2048) return { status: 'unchanged' };
        await toolbox.run('search_events', JSON.parse(output));
      }
      signal.throwIfAborted();
      if (toolbox.suggestion) return { status: 'matched', suggestion: toolbox.suggestion };
    } catch {
      if (signal.aborted) return { status: 'interrupted' };
      // An unavailable tool implementation can still support structured output.
    } finally {
      signal.removeEventListener('abort', cleanup);
      cleanup();
    }
  }
  return { status: supported ? 'unchanged' : 'unavailable' };
}

/** User initiated only. No implicit model downloads, network fallback or generated result cards. */
export async function askOnDevice(
  engine: SearchEngine,
  request: SearchRequest,
  days: number,
  parent: AbortSignal,
): Promise<LocalAnswer> {
  if (parent.aborted || !request.filters.query.trim()) return { status: 'unchanged' };
  if (!globalThis.isSecureContext) return { status: 'unavailable' };
  const controller = new AbortController();
  const abort = () => controller.abort();
  const timer = setTimeout(abort, 12_000);
  parent.addEventListener('abort', abort, { once: true });
  const expired = new Promise<LocalAnswer>((resolve) =>
    controller.signal.addEventListener('abort', () => resolve({ status: 'interrupted' }), {
      once: true,
    }),
  );
  try {
    // Bound even uncooperative availability, create and prompt implementations.
    return await Promise.race([
      invoke(globalThis as PromptBrowser, engine, request, days, controller.signal),
      expired,
    ]);
  } catch {
    return { status: 'unavailable' };
  } finally {
    clearTimeout(timer);
    parent.removeEventListener('abort', abort);
    abort();
  }
}
