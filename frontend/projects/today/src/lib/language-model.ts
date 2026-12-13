export interface LanguageModel {
  availability(options: object): Promise<string>;
  create(options: object): Promise<{
    prompt(text: string, options: { signal: AbortSignal }): Promise<string>;
    destroy(): void;
  }>;
}
