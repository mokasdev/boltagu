const one = selector => document.querySelector(selector);
const all = selector => [...document.querySelectorAll(selector)];
const art = 'assets/v1/';
const reduced = matchMedia('(prefers-reduced-motion: reduce)');
const language = one('#language');
const buddy = one('#buddy');
const pet = one('.pet');
const feed = one('#feed');
const reset = one('#reset');
const reply = one('#reply');
const look = one('#look');
let english = false;
let fullness = 0;
let release;
let strokeStart;
let previous;
let distance = 0;

function displayCheeks() {
  all('.meter i').forEach((seed, i) => seed.classList.toggle('filled', i < fullness));
  reset.disabled = fullness === 0;
  feed.disabled = fullness === 3;
  one('#feed span').textContent = fullness === 3
    ? (english ? 'Cheeks full!' : '볼이 꽉 찼어요!')
    : (english ? 'Give a seed' : '씨앗 주기');
  reply.textContent = english ? `Cheeks: ${fullness} of 3` : `볼주머니에 씨앗 ${fullness}개`;
}

function showPet(state) {
  const src = `${art}${state}-${fullness}.webp`;
  if (buddy.getAttribute('src') !== src) buddy.src = src;
}

function pat() {
  clearTimeout(release);
  showPet('pet');
  reply.textContent = english ? 'Boltagu leans into your hand.' : '볼따구가 손에 기댔어요.';
  release = setTimeout(() => showPet('idle'), 1150);
}
function clearStroke() {
  previous = undefined;
  distance = 0;
}
pet.addEventListener('pointermove', event => {
  if (!event.isPrimary) return;
  const rect = pet.getBoundingClientRect();
  const x = (event.clientX - rect.left) / rect.width;
  const y = (event.clientY - rect.top) / rect.height;
  if (x < .23 || x > .77 || y > .53) return clearStroke();
  if (previous === undefined || event.timeStamp - strokeStart > 450) {
    strokeStart = event.timeStamp;
    distance = 0;
  } else {
    distance += Math.abs(x - previous);
  }
  previous = x;
  if (distance > .09) {
    pat();
    distance = 0;
  }
});
pet.addEventListener('pointerleave', clearStroke);
pet.addEventListener('pointercancel', clearStroke);
pet.addEventListener('click', pat);
function fill(amount) {
  clearTimeout(release);
  fullness = amount;
  displayCheeks();
  showPet('idle');
}
feed.addEventListener('click', event => {
  fill(fullness + 1);
  if (!reduced.matches && event.detail) {
    buddy.getAnimations().forEach(animation => animation.cancel());
    buddy.animate([{transform:'scale(1)'},{transform:'scale(1.055,.96)'},{transform:'scale(1)'}],
      {duration:270, easing:'ease-out'});
  }
  if (feed.disabled) reset.focus({preventScroll:true});
});
reset.addEventListener('click', () => {
  fill(0);
  feed.focus({preventScroll:true});
});

const groups = ['#coats','#hats'].map(selector => all(`${selector} button`));
function dress() {
  const selected = groups.map(group => group.findIndex(button => button.getAttribute('aria-pressed') === 'true'));
  const name = groups.map((group, i) => group[selected[i]].textContent.trim()).join(', ');
  look.alt = english ? `Hamster: ${name}` : `햄스터: ${name}`;
  const src = `${art}look-${selected.join('-')}.webp`;
  if (look.getAttribute('src') !== src) look.src = src;
}
groups.forEach(group => group.forEach(button => button.addEventListener('click', () => {
  group.forEach(option => option.setAttribute('aria-pressed', String(option === button)));
  dress();
})));

const poses = all('[data-mood]');
function stills() {
  poses.forEach(button => {
    const img = button.querySelector('img');
    if (img.src.endsWith('-play.webp')) img.src = `${art}${button.dataset.mood}.webp`;
  });
}
poses.forEach(button => button.addEventListener('click', () => {
  if (reduced.matches) return;
  stills();
  const image = button.querySelector('img');
  image.src = `${art}${button.dataset.mood}-play.webp`;
}));
document.addEventListener('visibilitychange', () => {
  if (document.hidden) stills();
});
function playbackMode() {
  if (reduced.matches) stills();
  poses.forEach(button => { button.disabled = reduced.matches; });
  one('#movie-hint').hidden = reduced.matches;
  one('#still-hint').hidden = !reduced.matches;
}
reduced.addEventListener('change', playbackMode);
playbackMode();

const translations = all('[data-en]').map(node => [node, node.textContent]);
const labels = all('[data-label]').map(node => [node,node.getAttribute('aria-label')]);
const title = document.title;
const petAlt = buddy.alt;
function setLanguage(en) {
  english = en;
  document.documentElement.lang = en ? 'en' : 'ko';
  document.title = en ? 'Boltagu | A tiny 3D hamster for Windows' : title;
  translations.forEach(([el, ko]) => { el.textContent = en ? el.dataset.en : ko; });
  labels.forEach(([el, ko]) => el.setAttribute('aria-label', en ? el.dataset.label : ko));
  buddy.alt = en ? buddy.dataset.alt : petAlt;
  language.lang = en ? 'ko' : 'en';
  language.querySelector('span').textContent = en ? '한국어' : 'English';
  displayCheeks();
  dress();
}
language.addEventListener('click', () => {
  setLanguage(!english);
  try { localStorage.setItem('lang', document.documentElement.lang); } catch {}
});
let preferred;
try { preferred = localStorage.getItem('lang'); } catch {}
setLanguage(preferred ? preferred === 'en' : !navigator.language.toLowerCase().startsWith('ko'));
pet.disabled = false;
language.hidden = one('.hint').hidden = one('.feeding').hidden = one('.choices').hidden = false;
