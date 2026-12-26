(() => {
  const dialog = document.getElementById('smartscreen');
  const confirm = dialog.querySelector('.actions a');
  document.querySelectorAll('a[download]').forEach(link => {
    if (link === confirm) return;
    link.addEventListener('click', event => {
      if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
      event.preventDefault();
      const name = link.href.split('/').pop();
      const digest = document.getElementById('digest');
      confirm.href = link.href;
      dialog.querySelector('.file').textContent = name;
      dialog.querySelector('.command').textContent = `Get-FileHash ${name}`;
      // release.js가 배포 정보와 링크의 버전이 같을 때만 채운다.
      dialog.querySelector('.hash').textContent = digest.hidden ? '' : digest.textContent;
      dialog.showModal();
    });
  });
  confirm.addEventListener('click', () => dialog.close());
  dialog.addEventListener('click', event => { if (event.target === dialog) dialog.close(); });
})();
