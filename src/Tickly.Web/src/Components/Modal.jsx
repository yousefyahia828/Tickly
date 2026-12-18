import { useEffect } from 'react';
import Icon from './Icon';
import ScrollArea from './ui/ScrollArea';

// The header stays put and the body scrolls, so a tall form never pushes its title or close button off screen.
export default function Modal({ title, onClose, narrow = false, wide = false, children }) {
  useEffect(() => {
    const onKey = (e) => e.key === 'Escape' && onClose();
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [onClose]);

  return (
    <div className="modal-backdrop" onMouseDown={(e) => e.target === e.currentTarget && onClose()}>
      <div className={`modal${narrow ? ' narrow' : ''}${wide ? ' wide' : ''}`} role="dialog" aria-modal="true" aria-label={title}>
        <header className="modal-head">
          <h2>{title}</h2>
          <button type="button" className="icon-btn" aria-label="Close" onClick={onClose}><Icon name="x" /></button>
        </header>
        <ScrollArea className="modal-body" contentClassName="modal-body-content">
          {children}
        </ScrollArea>
      </div>
    </div>
  );
}
