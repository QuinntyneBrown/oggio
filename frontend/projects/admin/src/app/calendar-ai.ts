import type { Preview } from './jobs-api';

const zones = [
  'America/Toronto',
  'America/Vancouver',
  'America/Edmonton',
  'America/Halifax',
  'UTC',
  'unknown',
];
const formats = ['ical', 'rss', 'jsonld'];
const schema = {
  type: 'object',
  additionalProperties: false,
  required: ['format', 'zone', 'venueIndex', 'confidence', 'missing'],
  properties: {
    format: { type: 'string', enum: formats },
    zone: { type: 'string', enum: zones },
    venueIndex: { type: 'integer', minimum: -1, maximum: 7 },
    confidence: { type: 'string', enum: ['low', 'medium', 'high'] },
    missing: {
      type: 'array',
      items: { type: 'string', enum: ['zone', 'venue', 'coordinates', 'age', 'price'] },
    },
  },
};
export interface Suggestion {
  format: string;
  zone: string;
  venueIndex: number;
  confidence: string;
  missing: string[];
}
export function validateSuggestion(raw: string, preview: Preview): Suggestion {
  const x: Suggestion = JSON.parse(raw);
  if (
    !x ||
    Object.keys(x).length !== schema.required.length ||
    !schema.required.every((k) => Object.hasOwn(x, k)) ||
    !formats.includes(x.format) ||
    x.format !== preview.format ||
    !zones.includes(x.zone) ||
    !Number.isInteger(x.venueIndex) ||
    x.venueIndex < -1 ||
    x.venueIndex >= preview.venues.length ||
    !schema.properties.confidence.enum.includes(x.confidence) ||
    !Array.isArray(x.missing) ||
    x.missing.length > 5 ||
    !x.missing.every((k) => schema.properties.missing.items.enum.includes(k))
  )
    throw Error('Invalid suggestion');
  return x;
}
const english = [{ type: 'text', languages: ['en'] }];
const options = {
  expectedInputs: english,
  expectedOutputs: english,
  samplingMode: 'most-predictable',
};
interface Session {
  prompt(
    text: string,
    options: { signal: AbortSignal; responseConstraint: typeof schema },
  ): Promise<string>;
  destroy(): void;
}
interface ChromeModel {
  availability(options: object): Promise<string>;
  create(options: object): Promise<Session>;
}
const chromeModel = () => (window as Window & { LanguageModel?: ChromeModel }).LanguageModel;
export async function availability(provider: string) {
  if (provider === 'Gemma')
    return 'gpu' in navigator ? 'Choose a local Gemma .task or .bin file' : 'WebGPU unavailable';
  return (await chromeModel()?.availability(options)) ?? 'unavailable';
}
export function evidence(preview: Preview) {
  // No publisher prose, identifiers, links, names, credentials or admin input.
  return JSON.stringify({
    format: preview.format,
    localTimesWithoutZone: preview.localTimes,
    venueCount: preview.venues.length,
    samples: preview.samples.slice(0, 4).map((s) => ({
      start: new Date(s.start).toISOString(),
      venueIndex: preview.venues.indexOf(s.venue),
      priceKnown: s.price != null,
      ageKnown: s.minAge > 0 || s.maxAge < 120,
    })),
    accepted: preview.accepted,
    rejected: preview.rejected,
  });
}
export async function suggest(
  preview: Preview,
  provider: string,
  file: File | undefined,
  signal: AbortSignal,
  progress: (text: string) => void,
) {
  const prompt =
    'Return only a JSON object for calendar mapping. Keep the detected format. Parsed timestamps are normalized. Without an explicit publisher zone use unknown and flag zone. Use venueIndex -1 if unknown. Example {"format":"ical","zone":"unknown","venueIndex":-1,"confidence":"low","missing":["zone","coordinates"]}. Facts ' +
    evidence(preview);
  let raw: string;
  if (provider === 'Gemma') {
    if (!file) throw Error('Select a local model');
    const { FilesetResolver, LlmInference } = await import('@mediapipe/tasks-genai');
    signal.throwIfAborted();
    const wasm = await FilesetResolver.forGenAiTasks('/gemma');
    signal.throwIfAborted();
    let loaded = 0;
    const reader = file
      .stream()
      .pipeThrough(
        new TransformStream<Uint8Array, Uint8Array>({
          transform(chunk, controller) {
            signal.throwIfAborted();
            loaded += chunk.byteLength;
            progress('Loading Gemma · ' + Math.round((100 * loaded) / file.size) + '%');
            controller.enqueue(chunk);
          },
        }),
      )
      .getReader();
    const stop = () => void reader.cancel().catch(() => undefined);
    signal.addEventListener('abort', stop, { once: true });
    const model = await LlmInference.createFromOptions(wasm, {
      baseOptions: { modelAssetBuffer: reader },
      topK: 1,
      temperature: 0,
      maxTokens: 1536,
    });
    signal.removeEventListener('abort', stop);
    const cancel = () => model.cancelProcessing();
    try {
      signal.throwIfAborted();
      signal.addEventListener('abort', cancel, { once: true });
      progress('Running Gemma locally…');
      raw = await model.generateResponse(prompt + ' Schema ' + JSON.stringify(schema));
    } finally {
      signal.removeEventListener('abort', cancel);
      model.close();
    }
  } else {
    const model = chromeModel();
    if (!model) throw Error('Unavailable');
    const session = await model.create({
      ...options,
      signal,
      monitor: (target: EventTarget) =>
        target.addEventListener(
          'downloadprogress',
          (event) => {
            if (!signal.aborted)
              progress(
                'Downloading Gemini Nano · ' +
                  Math.round(100 * (event as ProgressEvent).loaded) +
                  '%',
              );
          },
          { signal },
        ),
    });
    try {
      signal.throwIfAborted();
      progress('Running Gemini Nano locally…');
      raw = await session.prompt(prompt, { signal, responseConstraint: schema });
    } finally {
      session.destroy();
    }
  }
  signal.throwIfAborted();
  return validateSuggestion(raw.trim(), preview);
}
