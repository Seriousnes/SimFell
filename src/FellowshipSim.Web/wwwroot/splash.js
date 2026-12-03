// The loading page (index.html): downloads the runtime's bundle (bundle.js), starts Blazor from it, and shows a dialog
// when the app cannot start: an error to try again, or a new version to install. Plain script with no file of the app's build, so it runs when the
// build's files do not. A page with no bundle named (the dev server, a publish before tools/bundle-browser-app.cs) starts
// Blazor with the runtime's own download of each file.
(function () {
  'use strict';

  /** Set by Reset cache for the next start: the bundle comes from the server. */
  const FreshKey = 'simfell-fresh-start';

  const fresh = sessionStorage.getItem(FreshKey) != null;
  sessionStorage.removeItem(FreshKey);

  /** The bundle's address, from the page's simfell-bundle meta (tools/bundle-browser-app.cs fills it in); null without one. */
  const bundleAddress = document.querySelector('meta[name="simfell-bundle"]')?.content || null;

  const element = id => document.getElementById(id);

  /** True until the app's first render takes the loading page's place. */
  const loading = () => document.querySelector('#app > .splash') != null;

  function setStatus(text) {
    const status = element('splash-status');
    if (status) status.textContent = text;
  }

  function setProgress(loaded, total) {
    if (total) document.documentElement.style.setProperty('--splash-progress', `${Math.min(100, loaded / total * 100)}%`);
  }

  // The dialog's title and text in a visitor's words, and its action: 'update' (one button, Install update), 'reset'
  // (Reset cache is the suggested button) or 'reload' (Reload is). A problem's `kind` is bundle.js's BundleError's:
  // 'status' with the answer's code, 'damaged' or 'unreachable'; any other problem has none. The details have the rest.
  function explain(problem) {
    // A file the page names is gone from the site: a deploy took the page's version away.
    if (problem.kind === 'status' && problem.answer.code === 404) {
      return { title: 'SimFell update', text: 'A new version is available.', action: 'update' };
    }
    return {
      title: 'SimFell did not load',
      text: 'An error occurred during loading. Try again shortly.',
      action: problem.kind === 'damaged' ? 'reset' : 'reload',
    };
  }

  // The problem's own text, for a report: the file, the server's answer and its headers, and the error.
  function detail(problem) {
    return [
      problem.address ? new URL(problem.address, document.baseURI).href : null,
      problem.answer?.status,
      ...(problem.answer?.headers ?? []),
      ...(problem.detail ?? []),
      String(problem.message ?? problem),
    ].filter(line => line).join('\n');
  }

  // A script of the page with a failed load has no status of its own: the server's answer to a request for it says
  // whether it is missing (a new version), refused or out of reach.
  async function scriptProblem(address, message) {
    try {
      const response = await fetch(address, { cache: 'no-store' });
      const answer = { code: response.status, status: `${response.status} ${response.statusText}`.trim(), headers: [] };
      return { kind: response.ok ? null : 'status', address, answer, message };
    } catch {
      return { kind: 'unreachable', address, message };
    }
  }

  // An error nothing caught while the loading page shows: the runtime reports a failed start that way, and Blazor.start
  // then never ends.
  function onStartError(error) {
    if (loading() && element('splash-error').hidden) showError(error ?? 'An error with no text.');
  }

  function showError(problem) {
    console.error(problem);
    const { title, text, action } = explain(problem);
    setStatus(text);
    element('splash-error-title').textContent = title;
    element('splash-error-text').textContent = text;
    element('splash-error-detail').textContent = detail(problem);
    // Install update is Reset cache under an update's name, with no Reload beside it. The suggested button is the gold
    // one, last in the row as a dialog's confirming button is, and has the focus.
    const reset = element('splash-reset');
    const reload = element('splash-reload');
    reset.textContent = action === 'update' ? 'Install update' : 'Reset cache';
    reload.hidden = action === 'update';
    const [suggested, other] = action === 'reload' ? [reload, reset] : [reset, reload];
    suggested.classList.remove('secondary-button');
    other.classList.add('secondary-button');
    suggested.parentElement.append(other, suggested);
    element('splash-error').hidden = false;
    suggested.focus();
    // An app that renders all the same has no error to show.
    new MutationObserver((_, observer) => {
      if (loading()) return;
      element('splash-error').hidden = true;
      observer.disconnect();
    }).observe(element('app'), { childList: true });
  }

  // Fresh copies of the page and of every script and style sheet it names, from the server, over the browser's kept
  // ones; then the page again, with the bundle from the server too. The browser's storage (builds, results, fights) is
  // not touched.
  async function resetCache() {
    for (const button of [element('splash-reset'), element('splash-reload')]) button.disabled = true;
    element('splash-reset').textContent = 'Downloading…';
    const reload = url => fetch(url, { cache: 'reload' });
    try {
      // bundle.js is this script's own import, which no page names.
      const addresses = new Set([new URL('bundle.js', document.baseURI).href]);
      for (const page of new Set([location.href, document.baseURI])) {
        const response = await reload(page);
        const html = new DOMParser().parseFromString(await response.text(), 'text/html');
        const named = [
          ...[...html.querySelectorAll('link[rel~="stylesheet"][href]')].map(link => link.getAttribute('href')),
          ...[...html.querySelectorAll('script[src]')].map(script => script.getAttribute('src')),
          ...Object.values(importsOf(html)),
        ];
        for (const address of named) {
          const url = new URL(address, document.baseURI);
          if (url.origin === location.origin) addresses.add(url.href);
        }
      }
      await Promise.allSettled([...addresses].map(reload));
    } catch (e) {
      console.error('Reset cache', e);
    }
    sessionStorage.setItem(FreshKey, '1');
    location.reload();
  }

  function importsOf(html) {
    try {
      return JSON.parse(html.querySelector('script[type="importmap"]')?.textContent || '{}').imports ?? {};
    } catch {
      return {};
    }
  }

  // The bundle's files and the runtime's loader over them. The bundle's name has its hash, so the browser's kept copy
  // is the bundle: it comes with no request, and from the server after Reset cache.
  async function loadFiles() {
    setStatus('Downloading SimFell…');
    let module;
    try {
      module = await import('./bundle.js');
    } catch (e) {
      throw await scriptProblem('bundle.js', String(e?.message ?? e));
    }
    const files = await module.loadBundle(new URL(bundleAddress, document.baseURI).href,
      { cache: fresh ? 'reload' : 'force-cache', verify: true, progress: setProgress });
    return { files, loadBootResource: module.resourceLoader(files) };
  }

  async function start() {
    element('splash-reset').addEventListener('click', resetCache);
    element('splash-reload').addEventListener('click', () => location.reload());
    // Every script of the page has run by now: no Blazor means its script did not load.
    if (typeof window.Blazor?.start !== 'function') {
      const address = element('blazor-script')?.getAttribute('src') ?? '_framework/blazor.webassembly.js';
      showError(await scriptProblem(address, 'The Blazor script did not load.'));
      return;
    }
    try {
      const bundle = bundleAddress ? await loadFiles() : null;
      setStatus(bundle ? 'Starting…' : 'Loading SimFell…');
      window.addEventListener('unhandledrejection', event => onStartError(event.reason));
      window.addEventListener('error', event => onStartError(event.error ?? event.message));
      await window.Blazor.start(bundle ? { loadBootResource: bundle.loadBootResource } : {});
      // The runtime has every file: the bundle's bytes can go.
      bundle?.files.clear();
    } catch (e) {
      showError(e);
    }
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start, { once: true });
  else start();
})();
