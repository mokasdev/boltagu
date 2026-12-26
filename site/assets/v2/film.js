(() => {
  const film = document.querySelector('.film');
  const button = document.querySelector('.film-pause');
  const reduced = matchMedia('(prefers-reduced-motion: reduce)');
  // Safari는 VP9의 투명한 부분을 검게 그려서 정지 그림만 보인다.
  const still = () => reduced.matches || navigator.vendor === 'Apple Computer, Inc.' || navigator.connection?.saveData;
  let paused = false;
  let visible = true;
  function update() {
    button.hidden = still();
    if (still()) {
      if (film.hasAttribute('src')) { film.removeAttribute('src'); film.load(); }
      return;
    }
    if (paused || !visible || document.hidden) return film.pause();
    if (!film.hasAttribute('src')) film.src = film.dataset.src;
    film.play().catch(() => {});
  }
  function label() {
    const en = document.documentElement.lang === 'en';
    button.textContent = paused ? (en ? 'Play video' : '영상 재생') : (en ? 'Pause video' : '영상 멈춤');
    button.setAttribute('aria-pressed', String(paused));
  }
  button.addEventListener('click', () => { paused = !paused; label(); update(); });
  new MutationObserver(label).observe(document.documentElement, {attributes: true, attributeFilter: ['lang']});
  new IntersectionObserver(([entry]) => { visible = entry.isIntersecting; update(); }).observe(film);
  document.addEventListener('visibilitychange', update);
  reduced.addEventListener('change', update);
  label();
  update();
})();
