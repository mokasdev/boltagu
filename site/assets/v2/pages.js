(() => {
  const button = document.querySelector('#language');
  const labels = [...document.querySelectorAll('[data-en]')].map(el => [el, el.textContent]);
  const title = document.title;
  function set(en) {
    document.documentElement.lang = en ? 'en' : 'ko';
    document.title = en ? document.documentElement.dataset.title : title;
    for (const [el, ko] of labels) el.textContent = en ? el.dataset.en : ko;
    button.lang = en ? 'ko' : 'en';
    button.textContent = en ? '한국어' : 'English';
    document.dispatchEvent(new Event('locale'));
  }
  let lang;
  try { lang = localStorage.getItem('lang'); } catch {}
  set(lang ? lang === 'en' : !navigator.language.toLowerCase().startsWith('ko'));
  button.hidden = false;
  button.addEventListener('click', () => {
    set(document.documentElement.lang !== 'en');
    try { localStorage.setItem('lang', document.documentElement.lang); } catch {}
  });
})();
