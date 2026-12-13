import * as T from 'three/webgpu';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';

// The render clock comes from the encoder. Never rely on display refresh rate.
const renderer = new T.WebGPURenderer({ antialias: true, alpha: true });
const models = new GLTFLoader();
const textures = new T.TextureLoader();
const canvas = renderer.domElement;
const shapes = new Map();

function rounded(w, h, radius) {
  const x = w / 2, y = h / 2, r = radius;
  const path = new T.Shape();
  path.moveTo(-x + r, -y);
  path.lineTo(x-r, -y);
  path.absarc(x-r, -y+r, r, -Math.PI/2, 0);
  path.lineTo(x, y-r);
  path.absarc(x-r, y-r, r, 0, Math.PI/2);
  path.lineTo(-x+r, y);
  path.absarc(-x+r, y-r, r, Math.PI/2, Math.PI);
  path.lineTo(-x, -y+r);
  path.absarc(-x+r, -y+r, r, Math.PI, 1.5*Math.PI);
  const geo = new T.ShapeGeometry(path);
  const { position, uv } = geo.attributes;
  for (let i=0; i<position.count; i++) {
    uv.setXY(i, position.getX(i)/w+.5, position.getY(i)/h+.5);
  }
  return geo;
}
async function texture(src) {
  const t = await textures.loadAsync(src);
  t.colorSpace = T.SRGBColorSpace;
  t.anisotropy = 4;
  return t;
}

async function model(name, src, turn) {
  if (!shapes.has(name)) shapes.set(name, (await models.loadAsync('/docs/videos/.cache/'+name+'.glb')).scene);
  const phone = name==='phone', browser = name==='browser';
  const w = phone ? 3.6 : 12.8, h = phone ? 7.8 : 8;
  const width = phone ? 1080 : browser ? 1800 : 720;
  const height = phone ? 1800 : browser ? 1200 : 720;
  renderer.setSize(width, height, false);
  const a = width / height;
  const s = phone ? 4.64 : browser ? 4.6 : 2.35;
  const camera = new T.OrthographicCamera(-a*s,a*s,s,-s,.01,50);
  camera.position.z = 15;
  const scene = new T.Scene();
  const group = new T.Group();
  const body = shapes.get(name).clone();
  body.rotation.x = Math.PI/2;
  group.add(body);
  let screen;
  if(src) {
    const map = await texture(src);
    screen = new T.Mesh(rounded(w,h,phone?.32:.18), new T.MeshBasicMaterial({map}));
    screen.position.z = .238;
    group.add(screen);
  }
  group.rotation.set(phone ? -.1 : -.18,turn,phone ? -.084 : browser ? .012 : .18);
  const key = new T.DirectionalLight(0xfff6e6, 2.25);
  key.position.set(-4,7,10);
  scene.add(group, key, new T.HemisphereLight(0xfffbf8, 0xaebccc, 1.78));
  renderer.render(scene,camera);
  const frame = canvas.toDataURL('image/png');
  if (screen) {
    screen.material.map.dispose();
    screen.material.dispose();
    screen.geometry.dispose();
  }
  return frame;
}

const camera = new T.OrthographicCamera(-1,1,1,-1,.01,10);
camera.position.z=3;
const wipe = new T.Scene();
wipe.background = new T.Color('#f0603a');
const panels = [0,1].map(i=>{
  const obj = new T.Mesh(new T.PlaneGeometry(2,2), new T.MeshBasicMaterial());
  wipe.add(obj);
  return obj;
});
async function pair(sources) {
  renderer.setSize(1920,1080,false);
  const maps = await Promise.all(sources.map(texture));
  panels.forEach((p,i)=>{
    p.material.map?.dispose();
    p.material.map=maps[i];
    p.material.needsUpdate=true;
  });
}
function swipe(progress) {
  // Invert Oggio's standard cubic-bezier(.23, 1, .32, 1).
  let l=0, h=1;
  for (let k=0;k<16;k++){
    const t=(l+h)/2, u=1-t;
    if (3*u*u*t*.23+3*u*t*t*.32+t*t*t < progress) l=t;
    else h=t;
  }
  const p=1-(1-h)**3;
  panels[0].position.x=-2.02*p;
  panels[1].position.x=2.02*(1-p);
  renderer.render(wipe,camera);
  return canvas.toDataURL('image/jpeg',.96);
}
window.startStage=async()=>{
  await renderer.init();
  if (!renderer.backend.isWebGPUBackend) throw Error('A WebGPU device is required');
  window.stage={model,pair,swipe};
};
