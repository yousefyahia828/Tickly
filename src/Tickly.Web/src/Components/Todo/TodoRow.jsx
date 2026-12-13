import { useState } from 'react';
import useDueCountdown from '../../hooks/useDueCountdown';
import { burst } from '../../effects';
import { dueIn, formatDate, statusLabel } from '../../utils';
import Icon from '../Icon';
import Menu from '../ui/Menu';

// One todo line. Handlers are optional: only the actions you pass are shown.
export default function TodoRow({ todo, onComplete, onReopen, onEdit, onChangePriority, onReschedule, onDelete, onFocus, focusing = false, compact = false, index = 0 }) {
  const [leaving, setLeaving] = useState(false);
  const done = todo.isCompleted || todo.status === 'Completed';
  useDueCountdown(todo.dueOnUtc, !done); // wakes this row exactly when its due label changes, including the due instant
  const due = dueIn(todo.dueOnUtc);
  // The server flips the status when its overdue job runs; show it as soon as the due time passes.
  const status = !done && due.late ? 'Overdue' : todo.status;
  const toggle = done ? onReopen : onComplete;

  const handleToggle = (e) => {
    if (!toggle) return;
    if (done) { toggle(todo); return; }
    // Little celebration first, then the real request.
    burst(e.currentTarget);
    setLeaving(true);
    setTimeout(() => { Promise.resolve(toggle(todo)).finally(() => setLeaving(false)); }, 380);
  };

  // The API rejects due-date and priority changes on an active scored todo (they decide its points), so don't offer them.
  const locked = todo.isScored !== false && !done;

  const items = [
    onEdit && { label: 'Edit', icon: 'edit', onClick: () => onEdit(todo) },
    onChangePriority && !locked && { label: 'Change priority', icon: 'alert', onClick: () => onChangePriority(todo) },
    onReschedule && !done && !locked && { label: 'Change due date', icon: 'calendar', onClick: () => onReschedule(todo) },
    onDelete && { divider: true },
    onDelete && { label: 'Delete', icon: 'trash', danger: true, onClick: () => onDelete(todo) },
  ].filter(Boolean);

  return (
    <li className={`todo-row ${done ? 'is-done' : ''} ${leaving ? 'is-leaving' : ''}`} style={{ '--i': index }}>
      <button type="button" className="todo-check" disabled={!toggle || leaving} onClick={handleToggle}
        aria-label={done ? 'Reopen todo' : 'Complete todo'} title={done ? 'Reopen' : 'Complete'}>
        {done || leaving ? <Icon name="check" /> : null}
      </button>
      <div className="todo-main">
        <p className="todo-title">{todo.title}</p>
        {!compact && todo.description ? <p className="todo-desc">{todo.description}</p> : null}
        <p className="todo-meta">
          <span className={`chip prio-${String(todo.priority).toLowerCase()}`}>{todo.priority}</span>
          <span className={`chip status-${String(status).toLowerCase()}`}>{statusLabel(status)}</span>
          {todo.isScored === false
            ? <span className="chip scoring unscored" title="Completing this todo earns no points"><Icon name="star" />No points</span>
            : <span className="chip scoring scored" title="Completing this todo on time earns points"><Icon name="star" />Scored</span>}
        </p>
        {!compact && (
        <div className="todo-dates">
          {todo.createdOnUtc ? <span className="date-item"><Icon name="calendar" /><b>Created</b> {formatDate(todo.createdOnUtc)}</span> : null}
          {done ? (
            todo.completedOnUtc ? <span className="date-item tone-green"><Icon name="check" /><b>Done</b> {formatDate(todo.completedOnUtc)}</span> : null
          ) : (
            <span className={`date-item due ${due.late ? 'tone-red' : due.soon ? 'tone-amber' : ''}`}><Icon name="clock" /><b>Due</b> {formatDate(todo.dueOnUtc)} <em>{due.text}</em></span>
          )}
          {done ? <span className="date-item"><Icon name="clock" /><b>Was due</b> {formatDate(todo.dueOnUtc)}</span> : null}
        </div>
        )}
      </div>
      {onFocus && !done && (
        <button type="button" className={`icon-btn todo-focus ${focusing ? 'is-active' : ''}`} onClick={() => onFocus(todo)} disabled={focusing}
          aria-label={focusing ? `Focusing on ${todo.title}` : `Start a focus session on ${todo.title}`} title={focusing ? 'Focusing on this todo' : 'Start a focus session'}>
          <Icon name="timer" />
        </button>
      )}
      {items.length > 0 && (
        <div className="todo-actions">
          <Menu align="end" ariaLabel={`Actions for ${todo.title}`} triggerClassName="icon-btn" trigger={<Icon name="more" />} items={items} />
        </div>
      )}
    </li>
  );
}
