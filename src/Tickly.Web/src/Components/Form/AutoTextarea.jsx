import { useCallback, useEffect, useLayoutEffect, useRef } from 'react';

// A <textarea> that starts at minRows, grows with what is typed up to maxRows, and scrolls after that.
// No resize handle. Takes the same props as a <textarea>; the row limits are measured from the real element
// (font, padding and border included) rather than guessed from a line height.
export default function AutoTextarea({ value, minRows = 2, maxRows = 6, className = '', ...rest }) {
  const ref = useRef(null);

  const fit = useCallback(() => {
    const el = ref.current;
    if (!el) return;
    el.style.height = 'auto';
    el.rows = maxRows;
    const max = el.offsetHeight;
    el.rows = minRows;
    const min = el.offsetHeight;
    const content = el.scrollHeight + (el.offsetHeight - el.clientHeight); // scrollHeight leaves the border out
    el.style.height = `${Math.min(Math.max(content, min), max)}px`;
    el.style.overflowY = content > max ? 'auto' : 'hidden';
  }, [minRows, maxRows]);

  useLayoutEffect(fit, [fit, value]);

  // The same text wraps differently when the width changes.
  useEffect(() => {
    window.addEventListener('resize', fit);
    return () => window.removeEventListener('resize', fit);
  }, [fit]);

  return <textarea ref={ref} rows={minRows} className={`auto-textarea${className ? ` ${className}` : ''}`} value={value} {...rest} />;
}
