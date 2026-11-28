import { useCallback, useRef, useState } from 'react';
import Popover from './Popover';

// Button that opens a floating panel. `children` is a function: (close) => panel content.
export default function Dropdown({ trigger, ariaLabel, align = 'end', triggerClassName = '', panelClassName = '', width, children }) {
  const [open, setOpen] = useState(false);
  const btn = useRef(null);
  const close = useCallback((reason) => {
    setOpen(false);
    if (reason === 'escape' || reason === 'select') btn.current?.focus();
  }, []);

  return (
    <>
      <button ref={btn} type="button" className={`dd-trigger ${triggerClassName} ${open ? 'is-open' : ''}`}
        aria-label={ariaLabel} aria-haspopup="menu" aria-expanded={open} onClick={() => setOpen((o) => !o)}>
        {trigger}
      </button>
      <Popover anchorRef={btn} open={open} onClose={close} align={align} width={width} className={panelClassName}>
        {children(close)}
      </Popover>
    </>
  );
}
