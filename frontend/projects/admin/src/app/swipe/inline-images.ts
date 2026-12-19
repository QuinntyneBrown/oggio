import { Injectable, signal } from '@angular/core';

/** A picture the server made and holds as a draft until it is saved (L2-366). */
export interface InlinePicture {
  id: string;
  src: string;
  alt: string;
}
export type InlinePhase = 'idle' | 'generating' | 'preview' | 'saving' | 'saved';
export interface InlineState {
  phase: InlinePhase;
  /** The picture made and not yet saved. */
  preview: InlinePicture | null;
  /** What went wrong last, in words for the admin. */
  error: string;
}
/** How a page makes one picture from a prompt, and how it keeps one for an item. */
export interface InlineSource {
  make(prompt: string): Promise<InlinePicture | undefined>;
  keep(id: string, picture: InlinePicture): Promise<void>;
}

const idle: InlineState = { phase: 'idle', preview: null, error: '' };
const declined = 'Nano Banana wouldn’t make this one. Open the event to write your own prompt.';
const failed = 'Couldn’t generate an image. Try again.';
const expired = 'This preview has expired. Generate again.';
const unsaved = 'Image wasn’t saved. Try again.';
/** How long "Image saved" shows, in milliseconds. */
const SAID_FOR = 2500;

interface Refused {
  status?: number;
  error?: { detail?: unknown };
}

/**
 * Where each item's image stands on one page: being made, made and not saved, being saved, or saved
 * (L2-410). It lives with the page, not with a row, so a row scrolled out of the page and back still has
 * its preview, and leaving the page drops every preview.
 */
@Injectable()
export class InlineImages {
  private readonly states = signal<Record<string, InlineState>>({});
  /** The latest piece of work started for each item. An answer to an earlier one is ignored. */
  private readonly work = new Map<string, number>();
  private started = 0;

  of(id: string) {
    return this.states()[id] ?? idle;
  }
  private set(id: string, state: InlineState) {
    this.states.update((all) => ({ ...all, [id]: state }));
  }
  private begin(id: string) {
    this.work.set(id, ++this.started);
    return this.started;
  }

  /** One picture for an item. Nothing is stored on the item. */
  async generate(id: string, make: () => Promise<InlinePicture | undefined>) {
    const { phase } = this.of(id);
    if (phase === 'generating' || phase === 'saving') return;
    const mine = this.begin(id);
    this.set(id, { phase: 'generating', preview: null, error: '' });
    try {
      const picture = await make();
      // Dropped while it was being made: its card was swiped away or the view changed.
      if (this.work.get(id) !== mine) return;
      this.set(
        id,
        picture ? { phase: 'preview', preview: picture, error: '' } : { ...idle, error: failed },
      );
    } catch (error) {
      if (this.work.get(id) !== mine) return;
      const { status, error: body } = error as Refused;
      const sentence = typeof body?.detail === 'string' ? body.detail : '';
      this.set(id, {
        ...idle,
        error: status === 422 ? declined : status === 429 && sentence ? sentence : failed,
      });
    }
  }

  /** Keeps the preview. A preview too old to keep is dropped; any other failure leaves it to try again. */
  async save(id: string, keep: (picture: InlinePicture) => Promise<void>) {
    const { phase, preview } = this.of(id);
    if (phase !== 'preview' || !preview) return;
    const mine = this.begin(id);
    this.set(id, { phase: 'saving', preview, error: '' });
    try {
      await keep(preview);
      if (this.work.get(id) !== mine) return;
      this.set(id, { phase: 'saved', preview: null, error: '' });
      setTimeout(() => {
        if (this.work.get(id) === mine) this.drop(id);
      }, SAID_FOR);
    } catch (error) {
      if (this.work.get(id) !== mine) return;
      this.set(
        id,
        (error as Refused).status === 409
          ? { ...idle, error: expired }
          : { phase: 'preview', preview, error: unsaved },
      );
    }
  }

  /** Forgets an item's preview, its message and any picture still being made for it. */
  drop(id: string) {
    this.work.delete(id);
    this.states.update((all) => {
      const rest = { ...all };
      delete rest[id];
      return rest;
    });
  }
  /** Forgets every item's, as when the view changes. */
  clear() {
    this.work.clear();
    this.states.set({});
  }
}
