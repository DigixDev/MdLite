const host = window.chrome.webview;
const $ = s => document.querySelector(s);
const preview = $('#preview'), source = $('#source'), code = source.firstElementChild;

function setView(v) {
  document.body.className = v;
  localStorage.setItem('view', v);
}
setView(localStorage.getItem('view') || 'preview');

host.addEventListener('message', ({ data }) => {
  const top = [preview.scrollTop, source.scrollTop];
  if (!$('base')) {
    const base = document.createElement('base');
    base.href = 'https://doc.local/';
    document.head.append(base);
  }
  $('#path').textContent = data.path;

  delete code.dataset.highlighted;
  code.textContent = data.source;
  hljs.highlightElement(code);

  preview.innerHTML = data.html;
  preview.querySelectorAll('p,li,h1,h2,h3,h4,h5,h6,td,th,blockquote')
    .forEach(el => el.dir = 'auto');          // right-to-left text support
  preview.querySelectorAll('pre > code').forEach(block => {
    hljs.highlightElement(block);
    const btn = document.createElement('button');
    btn.textContent = 'Copy';
    btn.className = 'copy';
    btn.onclick = () => navigator.clipboard.writeText(block.textContent)
      .then(() => btn.textContent = 'Copied');
    const wrap = document.createElement('div');
    wrap.className = 'code';
    const pre = block.parentElement;
    pre.replaceWith(wrap);
    wrap.append(pre, btn);
  });
  [preview.scrollTop, source.scrollTop] = top;
});

$('#open').onclick = () => host.postMessage({ type: 'open' });
document.querySelectorAll('[data-view]')
  .forEach(b => b.onclick = () => setView(b.dataset.view));

document.addEventListener('keydown', e => {
  if (!e.ctrlKey) return;
  const view = { Digit1: 'preview', Digit2: 'source', Digit3: 'split' }[e.code];
  if (e.code === 'KeyO') { e.preventDefault(); host.postMessage({ type: 'open' }); }
  if (view) { e.preventDefault(); setView(view); }
});

preview.addEventListener('click', e => {
  const a = e.target.closest('a');
  if (!a) return;
  e.preventDefault();
  const href = a.getAttribute('href') || '';
  if (href.startsWith('#'))
    document.getElementById(decodeURIComponent(href.slice(1)))?.scrollIntoView();
  else host.postMessage({ type: 'link', href });
});

addEventListener('dragover', e => e.preventDefault());
addEventListener('drop', e => {
  e.preventDefault();
  if (e.dataTransfer.files.length)
    host.postMessageWithAdditionalObjects({ type: 'drop' }, e.dataTransfer.files);
});
