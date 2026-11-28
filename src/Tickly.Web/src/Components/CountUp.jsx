import { useEffect, useRef, useState } from 'react';

// Number that eases from its previous value to the new one.
export default function CountUp({ value, duration = 700 }) {
  const target = Number(value) || 0;
  const [shown, setShown] = useState(0);
  const current = useRef(0);

  useEffect(() => {
    if (window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) {
      current.current = target; setShown(target); return undefined;
    }
    const from = current.current;
    const start = performance.now();
    let raf;
    const tick = (now) => {
      const p = Math.min(1, (now - start) / duration);
      const value = Math.round(from + (target - from) * (1 - (1 - p) ** 3));
      current.current = value; setShown(value);
      if (p < 1) raf = requestAnimationFrame(tick);
    };
    raf = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(raf);
  }, [target, duration]);

  return <>{shown}</>;
}
