import { useEffect, useRef } from 'react';
import Icon from '../Icon';
import Dropdown from './Dropdown';

function MenuList({ items, header, close }) {
  const ref = useRef(null);
  useEffect(() => { ref.current?.querySelector('[role="menuitem"]')?.focus(); }, []);

  const onKeyDown = (e) => {
    const els = [...ref.current.querySelectorAll('[role="menuitem"]:not([disabled])')];
    const i = els.indexOf(document.activeElement);
    const go = (n) => { e.preventDefault(); els[(n + els.length) % els.length]?.focus(); };
    if (e.key === 'ArrowDown') go(i + 1);
    else if (e.key === 'ArrowUp') go(i - 1);
    else if (e.key === 'Home') go(0);
    else if (e.key === 'End') go(els.length - 1);
    else if (e.key === 'Tab') close('tab');
  };

  return (
    <div ref={ref} role="menu" onKeyDown={onKeyDown}>
      {header}
      {items.map((item, i) => (item.divider ? <div key={`d${i}`} className="menu-sep" role="separator" /> : (
        <button key={item.label} type="button" role="menuitem" className={`menu-item ${item.danger ? 'danger' : ''}`}
          disabled={item.disabled} onClick={() => { close('select'); item.onClick?.(); }}>
          {item.icon && <Icon name={item.icon} />}
          <span>{item.label}</span>
          {item.badge ? <em className="menu-badge">{item.badge}</em> : null}
        </button>
      )))}
    </div>
  );
}

// Dropdown action menu: items = [{ label, icon, onClick, danger, badge }, { divider: true }]
export default function Menu({ items, header, ...dropdown }) {
  return (
    <Dropdown {...dropdown} panelClassName={`menu-panel ${dropdown.panelClassName ?? ''}`}>
      {(close) => <MenuList items={items} header={header} close={close} />}
    </Dropdown>
  );
}
