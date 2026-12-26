if (location.protocol !== 'file:') {
  fetch('updates/stable.json').then(response => response.json()).then(data => {
    const path = `/v${data.version}/Boltagu-Windows-${data.version}.msi`;
    if (!document.querySelector('a[download]').href.endsWith(path) || !/^[a-f0-9]{64}$/.test(data.sha256)) return;
    const digest = document.getElementById('digest');
    digest.textContent = data.sha256;
    digest.hidden = false;
  }).catch(() => {});
}
