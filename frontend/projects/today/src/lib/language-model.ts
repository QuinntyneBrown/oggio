export interface LanguageModel {
  availability(options: object): Promise<string>;
  create(options: object): Promise<{
    prompt(text: string, options: { signal: AbortSignal }): Promise<string>;
    destroy(): void;
  }>;
}

export const english = {
  expectedInputs: [{ type: 'text', languages: ['en'] }],
  expectedOutputs: [{ type: 'text', languages: ['en'] }],
};

export async function installedModel() {
  if (!window.isSecureContext) return;
  try {
    const model = (window as Window & { LanguageModel?: LanguageModel }).LanguageModel;
    if (model && (await model.availability(english)) === 'available') return model;
  } catch {
    // A browser may expose the API but restrict model access for this page.
  }
  return;
}
