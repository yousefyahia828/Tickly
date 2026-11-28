import { useCallback, useEffect, useId, useRef, useState } from 'react';
import Icon from '../Icon';
import Popover from './Popover';

// Custom dropdown select (listbox pattern). options = [{ value, label, tone? }]
export default function Select({ value, onChange, options, label, className = '' }) {
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(0);
  const btn = useRef(null);
  const id = useId();
  const selected = options.findIndex((o) => o.value === value);
  const current = options[selected] ?? options[0];

  const show = () => { setActive(Math.max(0, selected)); setOpen(true); };
  const close = useCallback(() => setOpen(false), []);
  const choose = (opt) => { onChange(opt.value); setOpen(false); btn.current?.focus(); };

  useEffect(() => {
    if (open) document.getElementById(`${id}-${active}`)?.scrollIntoView({ block: 'nearest' });
  }, [open, active, id]);

  const onKeyDown = (e) => {
    if (!open) {
      if (['ArrowDown', 'ArrowUp', 'Enter', ' '].includes(e.key)) { e.preventDefault(); show(); }
      return;
    }
    const n = options.length;
    if (e.key === 'ArrowDown') { e.preventDefault(); setActive((a) => (a + 1) % n); }
    else if (e.key === 'ArrowUp') { e.preventDefault(); setActive((a) => (a - 1 + n) % n); }
    else if (e.key === 'Home') { e.preventDefault(); setActive(0); }
    else if (e.key === 'End') { e.preventDefault(); setActive(n - 1); }
    else if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); choose(options[active]); }
    else if (e.key === 'Tab') setOpen(false);
    else if (e.key.length === 1) {
      const hit = options.findIndex((o) => o.label.toLowerCase().startsWith(e.key.toLowerCase()));
      if (hit >= 0) setActive(hit);
    }
  };

  return (
    <div className={`select ${className}`}>
      <button ref={btn} type="button" className={`select-trigger ${open ? 'is-open' : ''}`} role="combobox"
        aria-label={label} aria-haspopup="listbox" aria-expanded={open} aria-controls={`${id}-list`}
        aria-activedescendant={open ? `${id}-${active}` : undefined}
        onClick={() => (open ? setOpen(false) : show())} onKeyDown={onKeyDown}>
        {current?.tone && <i className={`dot tone-${current.tone}`} />}
        <span className="select-value">{current?.label}</span>
        <Icon name="chevron" className="select-chevron" />
      </button>
      <Popover anchorRef={btn} open={open} onClose={close} className="select-panel">
        <ul id={`${id}-list`} role="listbox" aria-label={label}>
          {options.map((o, i) => (
            <li key={o.value} id={`${id}-${i}`} role="option" aria-selected={o.value === value}
              className={`select-option ${i === active ? 'is-active' : ''} ${o.value === value ? 'is-selected' : ''}`}
              onMouseEnter={() => setActive(i)} onClick={() => choose(o)}>
              {o.tone && <i className={`dot tone-${o.tone}`} />}
              <span>{o.label}</span>
              {o.value === value && <Icon name="check" className="select-check" />}
            </li>
          ))}
        </ul>
      </Popover>
    </div>
  );
}
