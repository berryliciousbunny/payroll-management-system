'use strict';

// Loaded in <head> before the stylesheet, so a dark page never flashes white.
// Follows the device's light or dark setting until the person picks one here.
// Any button with data-theme-toggle switches the mode, on any screen.
(() => {
  const key = 'payroll-theme';
  const device = window.matchMedia('(prefers-color-scheme: dark)');
  let choice = null;
  const read = value => ['light','dark'].includes(value) ? value : null;
  const current = () => choice || (device.matches ? 'dark' : 'light');
  function apply() {
    document.documentElement.dataset.theme = current();
    document.querySelector('meta[name="theme-color"]')?.setAttribute('content',current() === 'dark' ? '#0f1715' : '#f5f7f6');
  }
  // Storage can be blocked by the browser; the switch still works for this visit.
  try { choice = read(localStorage.getItem(key)); } catch { }
  apply();
  device.addEventListener('change',apply);
  window.addEventListener('storage',e => { if (e.key === key) { choice = read(e.newValue); apply(); } });
  document.addEventListener('click',e => {
    if (!e.target.closest('[data-theme-toggle]')) return;
    choice = current() === 'dark' ? 'light' : 'dark';
    try { localStorage.setItem(key,choice); } catch { }
    apply();
  });
})();
