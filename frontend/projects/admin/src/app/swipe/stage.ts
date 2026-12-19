/**
 * The Swipe view's graphics (L2-411): a glow behind the card that takes the swipe's colour, the next
 * cards stacked in depth, and a burst of the tags' colours when a right swipe tags. WebGPU first, and
 * WebGL 2 where the browser has no WebGPU. `createStage` rejects when neither starts, and the view
 * keeps its CSS. No words are drawn here: the card and its text are page content.
 *
 * Three.js is imported here and nowhere else, so it is its own chunk, fetched when Swipe first opens.
 */
import type {
  BufferGeometry,
  Color,
  Group,
  Mesh,
  MeshBasicNodeMaterial,
  Texture,
} from 'three/webgpu';

/** How much of the card its picture takes. The card's own styles use the same share. */
export const PICTURE_SHARE = 0.56;

/** Where a card sits in the stack: 0 is on top. Each one behind is 5% smaller and 12 px higher. */
export function slot(place: number, cardHeight: number) {
  const scale = 1 - 0.05 * place;
  return { scale, lift: (cardHeight * (1 - scale)) / 2 + 12 * place };
}

export interface Stage {
  readonly backend: 'webgpu' | 'webgl';
  readonly canvas: HTMLCanvasElement;
  /** The stage's size, the card's size, and where the card's middle is from the stage's middle. */
  layout(
    width: number,
    height: number,
    cardWidth: number,
    cardHeight: number,
    x: number,
    y: number,
  ): void;
  /** How far the card has been dragged, how far it has turned, and the token its glow takes. */
  setDrag(x: number, degrees: number, token: string): void;
  /** Where the pointer is over the stage, from -1 to 1 each way. */
  setPointer(x: number, y: number): void;
  /** The cards behind, nearest first, and the card on top of them. */
  setStack(cards: readonly { id: string; src: string | null }[], top: string | null): void;
  /** Throws a burst in these tokens' colours. Answers whether one played. */
  burst(tokens: readonly string[]): boolean;
  dispose(): void;
}

/** Renderers that draw with the processor. */
const SOFTWARE = /swiftshader|llvmpipe|software/i;
const DEPTH = 90;
const RADIUS = 24;
const PARTICLES = 140;
/** How long the graphics may take to start, in milliseconds. */
const PATIENCE = 5000;
const tokens = {
  idle: '--color-brand-accent',
  burst: '--color-success-fg',
  line: '--color-border-default',
  surface: '--color-bg-surface',
  paper: '--color-bg-subtle',
};

export interface StageOptions {
  reduced: boolean;
  /** Called when the browser takes the graphics away after they have started. */
  lost?: () => void;
}

export function createStage(host: HTMLElement, options: StageOptions): Promise<Stage> {
  return new Promise<Stage>((resolve, reject) => {
    let late = false;
    const timer = setTimeout(() => {
      late = true;
      reject(new Error('The graphics took too long to start.'));
    }, PATIENCE);
    build(host, options).then(
      (stage) => {
        clearTimeout(timer);
        // Too late to be used: free it, so nothing draws behind a view that gave up on it.
        if (late) stage.dispose();
        else resolve(stage);
      },
      (error: unknown) => {
        clearTimeout(timer);
        reject(error);
      },
    );
  });
}

interface Adapter {
  isFallbackAdapter?: boolean;
  info?: { isFallbackAdapter?: boolean };
}

/**
 * What this browser can draw the stage with. Graphics drawn by the processor in place of a graphics
 * card are refused: they make the page slow, and the CSS looks nearly the same.
 */
export async function capable(): Promise<'webgpu' | 'webgl' | null> {
  const gpu = (navigator as unknown as { gpu?: { requestAdapter(): Promise<Adapter | null> } }).gpu;
  const adapter = await gpu?.requestAdapter().catch(() => null);
  if (adapter && !adapter.isFallbackAdapter && !adapter.info?.isFallbackAdapter) return 'webgpu';
  const context = document
    .createElement('canvas')
    .getContext('webgl2', { failIfMajorPerformanceCaveat: true });
  if (!context) return null;
  // Some browsers hand out a processor-drawn context all the same. Its name gives it away.
  const names = context.getExtension('WEBGL_debug_renderer_info');
  const name = names ? String(context.getParameter(names.UNMASKED_RENDERER_WEBGL)) : '';
  context.getExtension('WEBGL_lose_context')?.loseContext();
  return SOFTWARE.test(name) ? null : 'webgl';
}

interface StackCard {
  id: string;
  group: Group;
  base: Mesh;
  border: Mesh;
  photo: Mesh;
  baseMaterial: MeshBasicNodeMaterial;
  borderMaterial: MeshBasicNodeMaterial;
  photoMaterial: MeshBasicNodeMaterial;
  src: string | null;
  place: number;
  target: number;
  removeAt: number | null;
}

async function build(host: HTMLElement, { reduced, lost }: StageOptions): Promise<Stage> {
  // Asked before Three.js is fetched, so a browser that cannot draw it never downloads it.
  const kind = await capable();
  if (!kind) throw new Error('This browser has no fast graphics.');
  const THREE = await import('three/webgpu');
  const { uniform, uv, float, length, smoothstep } = await import('three/tsl');

  const renderer = new THREE.WebGPURenderer({
    antialias: true,
    alpha: true,
    forceWebGL: kind === 'webgl',
  });
  await renderer.init();
  // No more than twice the screen's base density, however dense the screen.
  renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
  renderer.setClearColor(new THREE.Color(0x000000), 0);
  const canvas = renderer.domElement as HTMLCanvasElement;
  // Decoration: not read out, and it takes no clicks or focus.
  canvas.setAttribute('aria-hidden', 'true');
  canvas.tabIndex = -1;
  Object.assign(canvas.style, {
    position: 'absolute',
    inset: '0',
    width: '100%',
    height: '100%',
    pointerEvents: 'none',
  });
  host.prepend(canvas);
  // A lost context or device draws nothing more. The view takes its CSS back.
  let ended = false;
  const gone = () => {
    if (!ended) lost?.();
  };
  canvas.addEventListener('webglcontextlost', gone);
  void (
    renderer.backend as { device?: { lost?: Promise<{ reason?: string }> } }
  ).device?.lost?.then((why) => {
    if (why.reason !== 'destroyed') gone();
  });
  const backend = (renderer.backend as { isWebGPUBackend?: boolean }).isWebGPUBackend
    ? 'webgpu'
    : 'webgl';

  // Colours come from the page's tokens, in whatever form the theme writes them.
  const probe = document.createElement('i');
  probe.hidden = true;
  host.append(probe);
  const brush = document.createElement('canvas').getContext('2d', { willReadFrequently: true });
  const colours = new Map<string, Color>();
  const bytes = (token: string) => {
    probe.style.color = `var(${token})`;
    if (!brush) return [126, 46, 233];
    brush.clearRect(0, 0, 1, 1);
    brush.fillStyle = getComputedStyle(probe).color;
    brush.fillRect(0, 0, 1, 1);
    return [...brush.getImageData(0, 0, 1, 1).data.slice(0, 3)];
  };
  const colour = (token: string) => {
    let known = colours.get(token);
    if (!known) {
      const [r, g, b] = bytes(token);
      known = new THREE.Color().setRGB(r / 255, g / 255, b / 255, THREE.SRGBColorSpace);
      colours.set(token, known);
    }
    return known;
  };
  const sayTheme = () => (canvas.dataset['surface'] = bytes(tokens.surface).join(' '));
  sayTheme();

  const scene = new THREE.Scene();
  const camera = new THREE.PerspectiveCamera(35, 1, 1, 6000);
  let distance = 1000;
  let cardWidth = 380;
  let cardHeight = 500;
  let centreX = 0;
  let centreY = 0;

  // The glow: one plane with a soft round falloff.
  const glowColour = uniform(new THREE.Color(colour(tokens.idle)));
  const glowStrength = uniform(0.2);
  const fromMiddle = length(uv().sub(0.5));
  const glowMaterial = new THREE.MeshBasicNodeMaterial({ transparent: true, depthWrite: false });
  glowMaterial.colorNode = glowColour;
  glowMaterial.opacityNode = float(1)
    .sub(smoothstep(0.16, 0.5, fromMiddle))
    .pow(1.6)
    .mul(glowStrength);
  const glow = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), glowMaterial);
  // Nothing here writes depth, so the order is given: the glow first, the deepest card next.
  glow.renderOrder = -1;
  scene.add(glow);

  // The stack: one rounded card for each event behind the top one.
  const cards = new Map<string, StackCard>();
  const textures = new Map<string, Texture>();
  const loader = new THREE.TextureLoader();
  let baseShape = rounded(THREE, cardWidth, cardHeight, RADIUS, RADIUS);
  let borderShape = rounded(THREE, cardWidth + 2, cardHeight + 2, RADIUS + 1, RADIUS + 1);
  let photoShape = rounded(THREE, cardWidth, cardHeight * PICTURE_SHARE, RADIUS, 0);
  let lastTop: string | null = null;

  /** Covers the picture's place, cropped about its middle as the card's own picture is. */
  const fit = (texture: Texture) => {
    const image = texture.image as { width?: number; height?: number } | undefined;
    if (!image?.width || !image.height) return;
    const picture = image.width / image.height;
    const place = cardWidth / (cardHeight * PICTURE_SHARE);
    if (picture > place) {
      texture.repeat.set(place / picture, 1);
      texture.offset.set((1 - place / picture) / 2, 0);
    } else {
      texture.repeat.set(1, picture / place);
      texture.offset.set(0, (1 - picture / place) / 2);
    }
  };
  const paint = (card: StackCard, src: string | null) => {
    card.src = src;
    const material = card.photoMaterial;
    const show = (texture: Texture | null) => {
      material.map = texture;
      material.color.copy(texture ? new THREE.Color(0xffffff) : colour(tokens.paper));
      material.needsUpdate = true;
    };
    if (!src) return show(null);
    const ready = textures.get(src);
    if (ready) return show(ready);
    loader.load(
      src,
      (texture) => {
        texture.colorSpace = THREE.SRGBColorSpace;
        fit(texture);
        textures.set(src, texture);
        // The card may have gone, or been given another picture, while this one loaded.
        if (cards.get(card.id) === card && card.src === src) show(texture);
      },
      undefined,
      // A picture that cannot be read leaves the card its plain colour.
      () => undefined,
    );
  };
  const make = (id: string, src: string | null, from: number): StackCard => {
    const material = (token: string) =>
      new THREE.MeshBasicNodeMaterial({
        transparent: true,
        depthWrite: false,
        color: colour(token),
      });
    const card: StackCard = {
      id,
      group: new THREE.Group(),
      baseMaterial: material(tokens.surface),
      borderMaterial: material(tokens.line),
      photoMaterial: material(tokens.paper),
      base: new THREE.Mesh(baseShape),
      border: new THREE.Mesh(borderShape),
      photo: new THREE.Mesh(photoShape),
      src: null,
      place: from,
      target: from,
      removeAt: null,
    };
    card.base.material = card.baseMaterial;
    card.border.material = card.borderMaterial;
    card.photo.material = card.photoMaterial;
    card.border.position.z = -0.4;
    card.photo.position.set(0, cardHeight / 2 - (cardHeight * PICTURE_SHARE) / 2, 0.4);
    card.group.add(card.border, card.base, card.photo);
    scene.add(card.group);
    paint(card, src);
    return card;
  };
  const free = (card: StackCard) => {
    scene.remove(card.group);
    for (const material of [card.baseMaterial, card.borderMaterial, card.photoMaterial])
      material.dispose();
    cards.delete(card.id);
    // A long pass must not keep every picture it has shown.
    const src = card.src;
    if (!src || [...cards.values()].some((other) => other.src === src)) return;
    textures.get(src)?.dispose();
    textures.delete(src);
  };

  // The theme can change under an open page. The colours are read again when it does.
  const recolour = () => {
    colours.clear();
    sayTheme();
    for (const card of cards.values()) {
      card.baseMaterial.color.copy(colour(tokens.surface));
      card.borderMaterial.color.copy(colour(tokens.line));
      if (!card.photoMaterial.map) card.photoMaterial.color.copy(colour(tokens.paper));
    }
  };
  const theme = new MutationObserver(recolour);
  theme.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
  const scheme = matchMedia('(prefers-color-scheme: dark)');
  scheme.addEventListener('change', recolour);

  // The burst: small discs thrown outwards from the card's edge.
  const disc = new THREE.CircleGeometry(1, 10);
  const discMaterial = new THREE.MeshBasicNodeMaterial({ transparent: true, depthWrite: false });
  const particles = new THREE.InstancedMesh(disc, discMaterial, PARTICLES);
  particles.frustumCulled = false;
  const flying = Array.from({ length: PARTICLES }, () => ({
    x: 0,
    y: 0,
    vx: 0,
    vy: 0,
    life: 0,
    span: 1,
    size: 0,
  }));
  const matrix = new THREE.Matrix4();
  const white = new THREE.Color(0xffffff);
  for (let i = 0; i < PARTICLES; i++) {
    particles.setMatrixAt(i, matrix.makeScale(0, 0, 0));
    particles.setColorAt(i, white);
  }
  particles.position.z = 2;
  particles.renderOrder = 200;
  scene.add(particles);

  let dragX = 0;
  let dragDegrees = 0;
  let dragToken = tokens.idle;
  let pointerX = 0;
  let pointerY = 0;
  let cameraX = 0;
  let cameraY = 0;
  let strength = 0.2;
  // No card on the stage, at the end of a round, so nothing to glow behind.
  let empty = false;
  const blend = new THREE.Color();
  let last = performance.now();
  // Frames that keep arriving late mean the graphics cost more than they give.
  let late = 0;

  const put = (card: StackCard) => {
    const at = slot(Math.max(0, card.place), cardHeight);
    const z = -DEPTH * card.place;
    // Deeper cards are drawn larger by this much, so they look the size the CSS stack gives them.
    const keep = (distance - z) / distance;
    card.group.position.set(centreX * keep, (centreY + at.lift) * keep, z);
    card.group.scale.setScalar(at.scale * keep);
    const opacity = Math.max(0, Math.min(1, 3 - card.place));
    card.baseMaterial.opacity = card.borderMaterial.opacity = card.photoMaterial.opacity = opacity;
    if (card.photoMaterial.map) card.photoMaterial.color.setScalar(1 - 0.06 * card.place);
    const order = 100 - Math.round(card.place * 10) * 3;
    card.border.renderOrder = order;
    card.base.renderOrder = order + 1;
    card.photo.renderOrder = order + 2;
  };

  void renderer.setAnimationLoop(() => {
    const now = performance.now();
    const gap = now - last;
    const elapsed = Math.min(0.05, gap / 1000);
    last = now;
    // Under about 20 frames a second for two seconds running, or a few frames that each take most of
    // a second: the view takes its CSS back. One long gap is a tab that was hidden, and passes.
    late = gap > 50 ? late + Math.min(20, Math.floor(gap / 50)) : Math.max(0, late - 1);
    if (late > 40) return gone();
    // With reduced motion nothing eases: each thing is where it belongs at once.
    const ease = reduced ? 1 : 1 - Math.exp(-elapsed * 14);

    const pull = Math.min(1, Math.abs(dragX) / 150);
    strength += ((empty ? 0 : 0.22 + pull * 0.78) - strength) * ease;
    glowStrength.value = strength;
    blend.copy(colour(tokens.idle)).lerp(colour(dragToken), pull);
    glowColour.value.lerp(blend, ease);
    glow.position.set(centreX + dragX * 0.85, centreY, -4);
    glow.rotation.z = (-dragDegrees * Math.PI) / 180;
    glow.scale.set(cardWidth * 2.3, cardHeight * 1.7, 1);

    for (const card of cards.values()) {
      card.place += (card.target - card.place) * ease;
      put(card);
      if (card.removeAt !== null && now > card.removeAt) free(card);
    }

    // The camera leans with the pointer, so the deeper cards shift most.
    if (!reduced) {
      cameraX += (pointerX * 26 - cameraX) * ease;
      cameraY += (-pointerY * 18 - cameraY) * ease;
    }
    camera.position.set(cameraX, cameraY, distance);
    camera.lookAt(0, 0, 0);

    let moving = false;
    for (let i = 0; i < PARTICLES; i++) {
      const one = flying[i];
      if (one.life <= 0) continue;
      moving = true;
      one.life -= elapsed;
      one.vx *= 0.94;
      one.vy = one.vy * 0.94 - 260 * elapsed;
      one.x += one.vx * elapsed;
      one.y += one.vy * elapsed;
      const left = Math.max(0, one.life / one.span);
      particles.setMatrixAt(
        i,
        matrix.makeScale(one.size * left, one.size * left, 1).setPosition(one.x, one.y, 0),
      );
    }
    if (moving) particles.instanceMatrix.needsUpdate = true;

    void renderer.render(scene, camera);
  });

  return {
    backend,
    canvas,
    layout(width, height, cardW, cardH, x, y) {
      const [w, h] = [Math.max(1, width), Math.max(1, height)];
      renderer.setSize(w, h, false);
      camera.aspect = w / h;
      // From here one unit at the card's depth is one CSS pixel.
      distance = h / 2 / Math.tan(((camera.fov / 2) * Math.PI) / 180);
      camera.updateProjectionMatrix();
      centreX = x;
      centreY = -y;
      if (Math.abs(cardW - cardWidth) < 0.5 && Math.abs(cardH - cardHeight) < 0.5) return;
      cardWidth = cardW;
      cardHeight = cardH;
      for (const shape of [baseShape, borderShape, photoShape]) shape.dispose();
      baseShape = rounded(THREE, cardWidth, cardHeight, RADIUS, RADIUS);
      borderShape = rounded(THREE, cardWidth + 2, cardHeight + 2, RADIUS + 1, RADIUS + 1);
      photoShape = rounded(THREE, cardWidth, cardHeight * PICTURE_SHARE, RADIUS, 0);
      for (const card of cards.values()) {
        card.base.geometry = baseShape;
        card.border.geometry = borderShape;
        card.photo.geometry = photoShape;
        card.photo.position.y = cardHeight / 2 - (cardHeight * PICTURE_SHARE) / 2;
      }
      textures.forEach(fit);
    },
    setDrag(x, degrees, token) {
      dragX = x;
      dragDegrees = degrees;
      if (Math.abs(x) > 4) dragToken = token;
    },
    setPointer(x, y) {
      pointerX = x;
      pointerY = y;
    },
    setStack(list, top) {
      const kept = new Set(list.map((card) => card.id));
      list.forEach(({ id, src }, i) => {
        let card = cards.get(id);
        // A card that comes back from an undo slides out from the top. A new one rises from behind.
        if (!card) cards.set(id, (card = make(id, src, id === lastTop ? 0 : 3)));
        else if (card.src !== src) paint(card, src);
        card.target = i + 1;
        card.removeAt = null;
      });
      for (const card of cards.values()) {
        if (kept.has(card.id)) continue;
        // The card that became the top one moves under the page's own card, then goes.
        card.target = card.id === top ? 0 : 3;
        card.removeAt ??= performance.now() + (reduced ? 0 : 340);
      }
      lastTop = top;
      empty = top === null;
    },
    burst(names) {
      if (reduced) return false;
      const palette = (names.length ? names : [tokens.burst]).map(colour);
      let thrown = 0;
      for (let i = 0; i < PARTICLES && thrown < 110; i++) {
        const one = flying[i];
        if (one.life > 0) continue;
        thrown++;
        const angle = Math.random() * Math.PI * 2;
        one.x = centreX + Math.cos(angle) * (cardWidth / 2) * 1.02;
        one.y = centreY + Math.sin(angle) * (cardHeight / 2) * 1.02;
        const speed = 220 + Math.random() * 420;
        // Thrown outwards, leaning the way the card flies.
        one.vx = Math.cos(angle) * speed + 260;
        one.vy = Math.sin(angle) * speed + 120;
        one.span = one.life = 0.55 + Math.random() * 0.35;
        one.size = 3 + Math.random() * 5;
        particles.setColorAt(i, palette[thrown % palette.length]);
      }
      if (particles.instanceColor) particles.instanceColor.needsUpdate = true;
      return thrown > 0;
    },
    dispose() {
      ended = true;
      canvas.removeEventListener('webglcontextlost', gone);
      void renderer.setAnimationLoop(null);
      theme.disconnect();
      scheme.removeEventListener('change', recolour);
      [...cards.values()].forEach(free);
      textures.forEach((texture) => texture.dispose());
      textures.clear();
      for (const shape of [baseShape, borderShape, photoShape, disc, glow.geometry])
        shape.dispose();
      glowMaterial.dispose();
      discMaterial.dispose();
      renderer.dispose();
      canvas.remove();
      probe.remove();
    },
  };
}

/** A rectangle with rounded corners whose picture maps from edge to edge. */
function rounded(
  THREE: typeof import('three/webgpu'),
  width: number,
  height: number,
  top: number,
  bottom: number,
): BufferGeometry {
  const [x, y] = [-width / 2, -height / 2];
  const shape = new THREE.Shape();
  shape.moveTo(x + bottom, y);
  shape.lineTo(x + width - bottom, y);
  shape.quadraticCurveTo(x + width, y, x + width, y + bottom);
  shape.lineTo(x + width, y + height - top);
  shape.quadraticCurveTo(x + width, y + height, x + width - top, y + height);
  shape.lineTo(x + top, y + height);
  shape.quadraticCurveTo(x, y + height, x, y + height - top);
  shape.lineTo(x, y + bottom);
  shape.quadraticCurveTo(x, y, x + bottom, y);
  const geometry = new THREE.ShapeGeometry(shape, 10);
  const points = geometry.attributes['position'];
  const map = new Float32Array(points.count * 2);
  for (let i = 0; i < points.count; i++) {
    map[i * 2] = (points.getX(i) + width / 2) / width;
    map[i * 2 + 1] = (points.getY(i) + height / 2) / height;
  }
  geometry.setAttribute('uv', new THREE.BufferAttribute(map, 2));
  return geometry;
}
