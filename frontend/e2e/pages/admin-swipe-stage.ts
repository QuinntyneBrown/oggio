import { AdminSwipePage } from './admin-swipe';

/** The graphics behind the Swipe card: Three.js on WebGPU or WebGL, or plain CSS (L2-411). */
export class AdminSwipeStagePage extends AdminSwipePage {
  readonly canvas = this.stage.locator('canvas');
  /** The stage once it has settled on a renderer, whichever it is. */
  readonly settled = this.deck.locator('.stage[data-stage="ready"]');

  /** A browser with neither WebGPU nor WebGL. Call before the page opens. */
  noGraphics() {
    return this.page.addInitScript(() => {
      Object.defineProperty(navigator, 'gpu', { get: () => undefined });
      const original = HTMLCanvasElement.prototype.getContext;
      HTMLCanvasElement.prototype.getContext = function (this: HTMLCanvasElement, kind: string) {
        return /webgl|webgpu/.test(kind)
          ? null
          : (original as (...all: unknown[]) => unknown).apply(this, [kind]);
      } as typeof original;
    });
  }
  /** A browser with WebGL and no WebGPU. Call before the page opens. */
  noWebGpu() {
    return this.page.addInitScript(() =>
      Object.defineProperty(navigator, 'gpu', { get: () => undefined }),
    );
  }
  /** A browser that draws WebGL with the processor, as one with no graphics card does. Call before the page opens. */
  softwareGraphics() {
    return this.page.addInitScript(() => {
      Object.defineProperty(navigator, 'gpu', { get: () => undefined });
      const original = HTMLCanvasElement.prototype.getContext;
      HTMLCanvasElement.prototype.getContext = function (
        this: HTMLCanvasElement,
        kind: string,
        options?: { failIfMajorPerformanceCaveat?: boolean },
      ) {
        return /webgl/.test(kind) && options?.failIfMajorPerformanceCaveat
          ? null
          : (original as (...all: unknown[]) => unknown).apply(this, [kind, options]);
      } as typeof original;
    });
  }
  /** A browser whose WebGPU never answers. Call before the page opens. */
  stalledGraphics() {
    return this.page.addInitScript(() =>
      Object.defineProperty(navigator, 'gpu', {
        get: () => ({
          requestAdapter: () => new Promise(() => undefined),
          getPreferredCanvasFormat: () => 'bgra8unorm',
        }),
      }),
    );
  }
  /** The browser takes the graphics away, as it does when the GPU resets. */
  loseGraphics() {
    return this.canvas.evaluate((canvas) =>
      (canvas as HTMLCanvasElement)
        .getContext('webgl2')
        ?.getExtension('WEBGL_lose_context')
        ?.loseContext(),
    );
  }
  /** A screen three times as dense as its CSS pixels. Call before the page opens. */
  denseScreen() {
    return this.page.addInitScript(() =>
      Object.defineProperty(window, 'devicePixelRatio', { get: () => 3 }),
    );
  }
  /** Counts the animated changes of view the page starts. Call before the page opens. */
  watchViewChanges() {
    return this.page.addInitScript(() => {
      const page = document as Document & { startViewTransition?: (change: () => void) => unknown };
      const start = page.startViewTransition?.bind(document);
      if (!start) return;
      page.startViewTransition = (change) => {
        document.documentElement.dataset['viewChanges'] = String(
          Number(document.documentElement.dataset['viewChanges'] ?? 0) + 1,
        );
        return start(change);
      };
    });
  }
  viewChanges() {
    return this.page.evaluate(() => Number(document.documentElement.dataset['viewChanges'] ?? 0));
  }
  canAnimateViews() {
    return this.page.evaluate(() => 'startViewTransition' in document);
  }
  /** What this browser can draw with, asked on a page with nothing of the app in the way. */
  async can() {
    // A file of the site, not a blank page: WebGPU is offered to a secure origin only.
    await this.open('/appearance.js');
    return this.page.evaluate(async () => {
      interface Adapter {
        isFallbackAdapter?: boolean;
        info?: { isFallbackAdapter?: boolean };
      }
      const gpu = (navigator as unknown as { gpu?: { requestAdapter(): Promise<Adapter | null> } })
        .gpu;
      const adapter = await gpu?.requestAdapter().catch(() => null);
      const context = document
        .createElement('canvas')
        .getContext('webgl2', { failIfMajorPerformanceCaveat: true });
      const names = context?.getExtension('WEBGL_debug_renderer_info');
      const name = names ? String(context!.getParameter(names.UNMASKED_RENDERER_WEBGL)) : '';
      return {
        // Graphics drawn by the processor do not count: the stage refuses them.
        webgl: !!context && !/swiftshader|llvmpipe|software/i.test(name),
        webgpu: !!adapter && !adapter.isFallbackAdapter && !adapter.info?.isFallbackAdapter,
      };
    });
  }
  /** Every script the page asks for from now on. */
  scripts() {
    const asked = new Set<string>();
    this.page.on('request', (request) => {
      if (request.resourceType() === 'script') asked.add(new URL(request.url()).pathname);
    });
    return asked;
  }
  /** Errors the page throws from now on. */
  errors() {
    const thrown: string[] = [];
    this.page.on('pageerror', (error) => thrown.push(error.message));
    return thrown;
  }
  /** A picture that cannot be read. */
  breakPicture(id: string) {
    return this.page.route('**/api/admin/photos/' + id, (route) => route.abort());
  }
  /** The token the glow takes its colour from, or nothing while the card rests. */
  glow() {
    return this.stage.getAttribute('data-glow');
  }
  /** How many bursts have played. */
  async bursts() {
    return Number((await this.stage.getAttribute('data-bursts')) ?? 0);
  }
  cardTransform() {
    return this.card.evaluate((card) => (card as HTMLElement).style.transform);
  }
  /** How many device pixels the canvas draws for each CSS pixel. */
  density() {
    return this.canvas.evaluate(
      (canvas) => (canvas as HTMLCanvasElement).width / canvas.clientWidth,
    );
  }
  /** The surface colour the graphics drew the stacked cards with, and the theme's own. */
  surfaces() {
    return this.canvas.evaluate((canvas) => {
      const probe = document.createElement('i');
      probe.style.color = 'var(--color-bg-surface)';
      canvas.parentElement!.append(probe);
      const brush = document.createElement('canvas').getContext('2d')!;
      brush.fillStyle = getComputedStyle(probe).color;
      brush.fillRect(0, 0, 1, 1);
      probe.remove();
      const [r, g, b] = brush.getImageData(0, 0, 1, 1).data;
      return { drawn: (canvas as HTMLElement).dataset['surface'], theme: `${r} ${g} ${b}` };
    });
  }
  canvasStyle() {
    return this.canvas.evaluate((canvas) => {
      const style = getComputedStyle(canvas);
      return { pointerEvents: style.pointerEvents, tabIndex: (canvas as HTMLElement).tabIndex };
    });
  }
}
