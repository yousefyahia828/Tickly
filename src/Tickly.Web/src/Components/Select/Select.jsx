import { useCallback, useEffect, useId, useLayoutEffect, useMemo, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import Icon from '../Icon';

const GAP = 6;

// Custom dropdown that replaces the native <select>. Accessible select-only combobox:
// click or Enter/Space/Arrows open it, Arrows/Home/End move, Enter/Space pick, Esc/Tab close,
// typing jumps to a matching option. The menu is rendered in a portal so modals never clip it.
//   <Select value={status} onChange={setStatus} options={[{ value: '', label: 'All' }, ...]} ariaLabel="Status" />
export default function Select({
  id, value, onChange, options, ariaLabel, placeholder = 'Select…',
  disabled = false, invalid = false, className = '', ...rest
}) {
  const autoId = useId();
  const baseId = id ?? autoId;
  const listId = `${baseId}-list`;
  const optionId = (i) => `${baseId}-opt-${i}`;

  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(-1);
  const [pos, setPos] = useState(null);
  const buttonRef = useRef(null);
  const listRef = useRef(null);
  const typed = useRef({ text: '', timer: 0 });

  const selectedIndex = useMemo(() => options.findIndex((o) => o.value === value), [options, value]);
  const selected = options[selectedIndex];

  const close = useCallback(() => setOpen(false), []);
  const openMenu = () => {
    if (disabled) return;
    setActive(selectedIndex >= 0 ? selectedIndex : 0);
    setOpen(true);
  };
  const choose = (index) => {
    const opt = options[index];
    if (!opt) return;
    if (opt.value !== value) onChange(opt.value);
    close();
    buttonRef.current?.focus();
  };

  // Place the menu under the button (flip above when there is no room), match its width.
  useLayoutEffect(() => {
    if (!open || !buttonRef.current) return;
    const rect = buttonRef.current.getBoundingClientRect();
    const menuHeight = Math.min(listRef.current?.scrollHeight ?? 0, 264);
    const below = window.innerHeight - rect.bottom - GAP;
    const flip = below < menuHeight && rect.top > below;
    setPos({
      left: rect.left,
      width: rect.width,
      ...(flip ? { bottom: window.innerHeight - rect.top + GAP } : { top: rect.bottom + GAP }),
      maxHeight: Math.max(120, Math.min(264, (flip ? rect.top : below) - 8)),
    });
  }, [open]);

  // Outside click, resize, and scrolling of anything except the menu itself close it.
  useEffect(() => {
    if (!open) return undefined;
    const onDown = (e) => {
      if (buttonRef.current?.contains(e.target) || listRef.current?.contains(e.target)) return;
      close();
    };
    const onScroll = (e) => { if (!listRef.current?.contains(e.target)) close(); };
    document.addEventListener('mousedown', onDown);
    window.addEventListener('resize', close);
    window.addEventListener('scroll', onScroll, true);
    return () => {
      document.removeEventListener('mousedown', onDown);
      window.removeEventListener('resize', close);
      window.removeEventListener('scroll', onScroll, true);
    };
  }, [open, close]);

  useEffect(() => {
    if (open && active >= 0) listRef.current?.children[active]?.scrollIntoView({ block: 'nearest' });
  }, [open, active, pos]);

  useEffect(() => () => window.clearTimeout(typed.current.timer), []);

  const move = (next) => setActive(Math.max(0, Math.min(options.length - 1, next)));

  const typeahead = (char) => {
    const t = typed.current;
    window.clearTimeout(t.timer);
    t.text += char.toLowerCase();
    t.timer = window.setTimeout(() => { t.text = ''; }, 600);
    const from = open ? active + (t.text.length === 1 ? 1 : 0) : selectedIndex + 1;
    const ordered = [...options.keys()].map((_, i) => (from + i) % options.length);
    const hit = ordered.find((i) => options[i].label.toLowerCase().startsWith(t.text));
    if (hit == null) return;
    if (open) setActive(hit); else if (options[hit].value !== value) onChange(options[hit].value);
  };

  const onKeyDown = (e) => {
    if (disabled || e.altKey || e.ctrlKey || e.metaKey) return;
    if (!open) {
      if (['ArrowDown', 'ArrowUp', 'Enter', ' '].includes(e.key)) { e.preventDefault(); openMenu(); }
      else if (e.key.length === 1) typeahead(e.key);
      return;
    }
    switch (e.key) {
      case 'ArrowDown': e.preventDefault(); move(active + 1); break;
      case 'ArrowUp': e.preventDefault(); move(active - 1); break;
      case 'Home': e.preventDefault(); move(0); break;
      case 'End': e.preventDefault(); move(options.length - 1); break;
      case 'Enter': case ' ': e.preventDefault(); choose(active); break;
      case 'Escape': e.preventDefault(); e.nativeEvent.stopPropagation(); close(); break; // do not also close a parent modal
      case 'Tab': close(); break;
      default: if (e.key.length === 1) typeahead(e.key);
    }
  };

  return (
    <>
      <button
        {...rest}
        ref={buttonRef}
        id={baseId}
        type="button"
        role="combobox"
        className={`select-trigger ${open ? 'is-open' : ''} ${invalid ? 'is-invalid' : ''} ${className}`.trim()}
        aria-label={ariaLabel}
        aria-haspopup="listbox"
        aria-expanded={open}
        aria-controls={open ? listId : undefined}
        aria-activedescendant={open && active >= 0 ? optionId(active) : undefined}
        aria-invalid={invalid || undefined}
        disabled={disabled}
        onClick={() => (open ? close() : openMenu())}
        onKeyDown={onKeyDown}
        onBlur={(e) => { if (!listRef.current?.contains(e.relatedTarget)) close(); }}
      >
        <span className={`select-value ${selected ? '' : 'is-placeholder'}`}>{selected ? selected.label : placeholder}</span>
        <Icon name="chevron" className="select-chevron" />
      </button>

      {open && createPortal(
        <ul
          ref={listRef}
          id={listId}
          role="listbox"
          aria-label={ariaLabel}
          className="select-menu"
          style={pos ?? { visibility: 'hidden' }}
          onMouseDown={(e) => e.preventDefault()} // keep focus on the trigger
        >
          {options.map((opt, i) => (
            <li
              key={String(opt.value)}
              id={optionId(i)}
              role="option"
              aria-selected={i === selectedIndex}
              className={`select-option ${i === active ? 'is-active' : ''} ${i === selectedIndex ? 'is-selected' : ''}`}
              onMouseEnter={() => setActive(i)}
              onClick={() => choose(i)}
            >
              <span>{opt.label}</span>
              {i === selectedIndex ? <Icon name="check" className="select-check" /> : null}
            </li>
          ))}
        </ul>,
        document.body,
      )}
    </>
  );
}
