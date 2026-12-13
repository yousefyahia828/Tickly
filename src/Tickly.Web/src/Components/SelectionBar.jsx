import Icon from './Icon';

// The bar that floats at the bottom while a list is in selection mode.
export default function SelectionBar({ label, count, hint, allSelected, onToggleAll, onDelete, busy = false }) {
  return (
    <div className="history-selection-bar" role="region" aria-label={label}>
      <div className="history-selection-summary"><strong>{count} selected</strong><span>{hint}</span></div>
      <div className="history-selection-actions">
        <button type="button" className="btn small ghost" onClick={onToggleAll}>{allSelected ? 'Deselect visible' : 'Select visible'}</button>
        <button type="button" className="btn small danger" disabled={count === 0 || busy} onClick={onDelete}><Icon name="trash" />Delete selected</button>
      </div>
    </div>
  );
}
