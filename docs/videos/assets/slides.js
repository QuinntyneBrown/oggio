const root = document.querySelector('main');
const sections = [...document.querySelectorAll('section')];
const query = new URLSearchParams(location.search);
const reduced = matchMedia('(prefers-reduced-motion: reduce)');
let active = -1;
let touch;
let timer;

function scale() {
  root.style.transform = 'translate(-50%, -50%) scale(' +
    Math.min(innerWidth / 1920, innerHeight / 1080) + ')';
}
function show(n, animate = false) {
  clearTimeout(timer);
  const i = Math.max(0, Math.min(sections.length - 1, n));
  if (active === i) return;
  const prev = sections[active], next = sections[i];
  if (animate && prev && !reduced.matches) {
    const d = i > active ? 100 : -100;
    const options = {duration:300, easing:'cubic-bezier(.23,1,.32,1)'};
    prev.classList.add('leaving');
    prev.animate([{translate:'0%'},{translate:-d+'%'}],options)
      .onfinish = () => prev.classList.remove('leaving');
    next.animate([{translate:d+'%'},{translate:'0%'}],options);
  }
  prev?.classList.remove('active');
  active = i;
  next.classList.add('active');
  fitTitle();
  if (query.has('play') && i < sections.length - 1)
    timer = setTimeout(() => show(i + 1, true), Number(next.dataset.seconds)*1000);
}
function fitTitle() {
  const title = sections[active].querySelector('h1');
  const copy = title.parentElement;
  let size = parseInt(getComputedStyle(title).fontSize,10);
  while(size > 50 && (title.scrollWidth > title.clientWidth || copy.offsetHeight > 720)) {
    title.style.fontSize = (size -= 2) + 'px';
  }
}
function move(n) {
  location.hash = String(Math.max(1, Math.min(sections.length, n + 1)));
}
addEventListener('resize', scale);
addEventListener('hashchange', () => show((Number(location.hash.slice(1))||1)-1,true));
addEventListener('keydown', e => {
  if (['ArrowRight','PageDown',' '].includes(e.key)) move(active + 1);
  if (['ArrowLeft','PageUp'].includes(e.key)) move(active - 1);
  if (e.key === 'Home') move(0);
  if (e.key === 'End') move(sections.length - 1);
});
addEventListener('pointerdown', e => touch=e.clientX);
addEventListener('pointerup', e => {
  if(touch === undefined) return;
  const delta = e.clientX - touch;
  move(active + (Math.abs(delta)>36 ? (delta<0 ? 1 : -1) : (e.clientX>innerWidth/2 ? 1 : -1)));
  touch = undefined;
});
scale();
show((Number(location.hash.slice(1)) || Number(query.get('slide')) || 1)-1);
document.fonts.ready.then(fitTitle);
