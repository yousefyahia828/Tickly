import { useCallback, useMemo, useState } from 'react';

// Selection mode for a list: on/off plus the ids that are chosen. History and Notifications share it.
//   const selection = useSelection();
//   selection.toggle(id); selection.setMany(ids, true); selection.exit();
export default function useSelection() {
  const [active, setActive] = useState(false);
  const [selected, setSelected] = useState(() => new Set());

  const enter = useCallback(() => setActive(true), []);
  const exit = useCallback(() => { setActive(false); setSelected(new Set()); }, []);
  const toggle = useCallback((id) => setSelected((previous) => {
    const next = new Set(previous);
    if (next.has(id)) next.delete(id); else next.add(id);
    return next;
  }), []);
  // Select (on = true) or unselect (on = false) several ids at once, e.g. a whole day.
  const setMany = useCallback((ids, on) => setSelected((previous) => {
    const next = new Set(previous);
    ids.forEach((id) => (on ? next.add(id) : next.delete(id)));
    return next;
  }), []);
  const allSelected = useCallback((ids) => ids.length > 0 && ids.every((id) => selected.has(id)), [selected]);

  return useMemo(() => ({
    active, selected, count: selected.size, enter, exit, toggle, setMany, allSelected,
    isSelected: (id) => selected.has(id),
  }), [active, selected, enter, exit, toggle, setMany, allSelected]);
}

// Props that turn a whole row into the checkbox while selecting: a click anywhere on it toggles it,
// and it works from the keyboard too (Space or Enter). Outside selection mode it adds nothing.
export function selectableProps(selection, id, label) {
  if (!selection.active) return {};
  const toggle = () => selection.toggle(id);
  return {
    role: 'checkbox',
    tabIndex: 0,
    'aria-checked': selection.isSelected(id),
    'aria-label': label,
    onClick: toggle,
    onKeyDown: (e) => {
      if (e.target !== e.currentTarget) return;
      if (e.key === ' ' || e.key === 'Enter') { e.preventDefault(); toggle(); }
    },
  };
}
