// Acceptance Test
// Traces to: L2-410
// Description: The page's record of each item's image moves through generating, preview, saving and saved, and says why when it cannot.
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { InlineImages, type InlinePicture } from './inline-images';

const picture: InlinePicture = { id: 'g1', src: '/api/admin/photos/g1', alt: 'Lanterns' };
/** A promise the test settles when it chooses. */
function later<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((yes, no) => {
    resolve = yes;
    reject = no;
  });
  return { promise, resolve, reject };
}

describe('InlineImages', () => {
  let images: InlineImages;
  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({ providers: [InlineImages] });
    images = TestBed.inject(InlineImages);
  });
  afterEach(() => vi.useRealTimers());

  it('goes from generating to a preview, then to saved, then back to idle', async () => {
    const made = later<InlinePicture>();
    const work = images.generate('a', () => made.promise);
    expect(images.of('a')).toEqual({ phase: 'generating', preview: null, error: '' });
    // Another item is untouched, and a second press while working asks for nothing.
    expect(images.of('b').phase).toBe('idle');
    const again = vi.fn();
    await images.generate('a', again);
    expect(again).not.toHaveBeenCalled();
    made.resolve(picture);
    await work;
    expect(images.of('a')).toEqual({ phase: 'preview', preview: picture, error: '' });

    const keep = vi.fn().mockResolvedValue(undefined);
    await images.save('a', keep);
    expect(keep).toHaveBeenCalledWith(picture);
    expect(images.of('a')).toEqual({ phase: 'saved', preview: null, error: '' });
    vi.advanceTimersByTime(2500);
    expect(images.of('a').phase).toBe('idle');
  });

  it('says why a picture could not be made', async () => {
    for (const [refusal, message] of [
      [
        { status: 422 },
        'Nano Banana wouldn’t make this one. Open the event to write your own prompt.',
      ],
      [
        {
          status: 429,
          error: { detail: 'You can generate 3 times a minute. Try again in 20 seconds.' },
        },
        'You can generate 3 times a minute. Try again in 20 seconds.',
      ],
      [{ status: 429 }, 'Couldn’t generate an image. Try again.'],
      [
        { status: 503, error: { detail: 'Image generation isn’t set up.' } },
        'Couldn’t generate an image. Try again.',
      ],
      [new Error('offline'), 'Couldn’t generate an image. Try again.'],
    ] as const) {
      await images.generate('a', () => Promise.reject(refusal));
      expect(images.of('a')).toEqual({ phase: 'idle', preview: null, error: message });
    }
    // The model answered with no picture.
    await images.generate('a', () => Promise.resolve(undefined));
    expect(images.of('a').error).toBe('Couldn’t generate an image. Try again.');
    // The next try clears the message.
    await images.generate('a', () => Promise.resolve(picture));
    expect(images.of('a')).toEqual({ phase: 'preview', preview: picture, error: '' });
  });

  it('keeps the preview when a save fails, and drops one that has expired', async () => {
    await images.generate('a', () => Promise.resolve(picture));
    await images.save('a', () => Promise.reject({ status: 500 }));
    expect(images.of('a')).toEqual({
      phase: 'preview',
      preview: picture,
      error: 'Image wasn’t saved. Try again.',
    });
    await images.save('a', () => Promise.reject({ status: 409 }));
    expect(images.of('a')).toEqual({
      phase: 'idle',
      preview: null,
      error: 'This preview has expired. Generate again.',
    });
  });

  it('drops a preview, and a picture that arrives after it was dropped', async () => {
    await images.generate('a', () => Promise.resolve(picture));
    images.drop('a');
    expect(images.of('a').phase).toBe('idle');

    const made = later<InlinePicture>();
    const work = images.generate('a', () => made.promise);
    images.drop('a');
    made.resolve(picture);
    await work;
    expect(images.of('a')).toEqual({ phase: 'idle', preview: null, error: '' });

    const other = later<InlinePicture>();
    const second = images.generate('b', () => other.promise);
    images.clear();
    other.reject({ status: 422 });
    await second;
    expect(images.of('b')).toEqual({ phase: 'idle', preview: null, error: '' });
  });
});
