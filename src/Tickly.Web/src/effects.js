const reduced = () => window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
const COLORS = ['#ffc266', '#ff7a7a', '#6fdc9b', '#7ad7ff', '#c79bff'];

// Small burst of particles around an element (used when a todo is completed).
export function burst(origin, { count = 14, spread = 70 } = {}) {
  if (reduced() || !origin) return;
  const r = origin.getBoundingClientRect();
  const cx = r.left + r.width / 2;
  const cy = r.top + r.height / 2;
  for (let i = 0; i < count; i += 1) {
    const el = document.createElement('span');
    const angle = Math.random() * Math.PI * 2;
    const dist = spread * (0.5 + Math.random() * 0.7);
    el.className = 'fx-particle';
    el.style.cssText = `left:${cx}px;top:${cy}px;--dx:${Math.cos(angle) * dist}px;--dy:${Math.sin(angle) * dist}px;--c:${COLORS[i % COLORS.length]};--r:${Math.random() * 360}deg;`;
    document.body.appendChild(el);
    el.addEventListener('animationend', () => el.remove(), { once: true });
  }
}

let lastRain = 0;
// Confetti falling from the top of the screen (level up). Debounced: level-ups can arrive twice.
export function confettiRain(count = 70) {
  if (reduced() || Date.now() - lastRain < 5000) return;
  lastRain = Date.now();
  for (let i = 0; i < count; i += 1) {
    const el = document.createElement('span');
    el.className = 'fx-confetti';
    el.style.cssText = `--x:${Math.random() * 100}vw;--dx:${(Math.random() - 0.5) * 240}px;--rot:${Math.random() * 900 - 450}deg;--t:${1.8 + Math.random() * 1.4}s;--d:${Math.random() * 0.5}s;--c:${COLORS[i % COLORS.length]};`;
    document.body.appendChild(el);
    el.addEventListener('animationend', () => el.remove(), { once: true });
  }
}
