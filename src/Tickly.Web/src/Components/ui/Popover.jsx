import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';

// Floating panel anchored to an element. It lives in a portal with fixed positioning, so
// modals and scroll areas never clip it, and it flips upward when there is no room below.
export default function Popover({ anchorRef, open, onClose, align = 'start', width, className = '', children }) {
  const panelRef = useRef(null);
  const [pos, setPos] = useState(null);

  const place = useCallback(() => {
    const anchor = anchorRef.current;
    const panel = panelRef.current;
    if (!anchor || !panel) return;
    const r = anchor.getBoundingClientRect();
    const w = panel.offsetWidth;
    const h = panel.offsetHeight;
    let left = align === 'end' ? r.right - w : r.left;
    left = Math.max(8, Math.min(left, window.innerWidth - w - 8));
    const room = window.innerHeight - r.bottom;
    const up = room < h + 16 && r.top > room;
    setPos({ left, top: up ? Math.max(8, r.top - h - 8) : r.bottom + 8, minWidth: width ?? r.width, origin: up ? 'bottom' : 'top' });
  }, [anchorRef, align, width]);

  useLayoutEffect(() => { if (open) place(); }, [open, place, children]);

  useEffect(() => {
    if (!open) return undefined;
    const reposition = () => place();
    const onDown = (e) => {
      if (panelRef.current?.contains(e.target) || anchorRef.current?.contains(e.target)) return;
      onClose('outside');
    };
    const onKey = (e) => { if (e.key === 'Escape') { e.stopPropagation(); onClose('escape'); } };
    window.addEventListener('resize', reposition);
    window.addEventListener('scroll', reposition, true);
    document.addEventListener('pointerdown', onDown);
    document.addEventListener('keydown', onKey);
    return () => {
      window.removeEventListener('resize', reposition);
      window.removeEventListener('scroll', reposition, true);
      document.removeEventListener('pointerdown', onDown);
      document.removeEventListener('keydown', onKey);
    };
  }, [open, place, onClose, anchorRef]);

  if (!open) return null;
  return createPortal(
    <div ref={panelRef} className={`popover ${className}`}
      style={pos ? { left: pos.left, top: pos.top, minWidth: pos.minWidth, '--origin': pos.origin } : { visibility: 'hidden', left: 0, top: 0 }}>
      {children}
    </div>,
    document.body,
  );
}
