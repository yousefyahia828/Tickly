import Icon from '../Icon';
import { formatDate, statusLabel } from '../../utils';

// One todo line. Handlers are optional: only the actions you pass are shown.
export default function TodoRow({ todo, onComplete, onReopen, onEdit, onReschedule, onDelete, compact = false }) {
  const done = todo.isCompleted || todo.status === 'Completed';
  const toggle = done ? onReopen : onComplete;
  return (
    <li className={`todo-row ${done ? 'is-done' : ''}`}>
      <button type="button" className="todo-check" disabled={!toggle} onClick={() => toggle?.(todo)}
        aria-label={done ? 'Reopen todo' : 'Complete todo'} title={done ? 'Reopen' : 'Complete'}>
        {done ? <Icon name="check" /> : null}
      </button>
      <div className="todo-main">
        <p className="todo-title">{todo.title}</p>
        {!compact && todo.description ? <p className="todo-desc">{todo.description}</p> : null}
        <p className="todo-meta">
          <span className={`chip prio-${String(todo.priority).toLowerCase()}`}>{todo.priority}</span>
          <span className={`chip status-${String(todo.status).toLowerCase()}`}>{statusLabel(todo.status)}</span>
          <span className="todo-due">{done && todo.completedOnUtc ? `Done ${formatDate(todo.completedOnUtc)}` : `Due ${formatDate(todo.dueOnUtc)}`}</span>
          {todo.isScored === false ? <span className="todo-due">No points</span> : null}
        </p>
      </div>
      <div className="todo-actions">
        {onEdit && <button type="button" className="icon-btn" title="Edit" aria-label="Edit" onClick={() => onEdit(todo)}><Icon name="edit" /></button>}
        {onReschedule && !done && <button type="button" className="icon-btn" title="Change due date" aria-label="Change due date" onClick={() => onReschedule(todo)}><Icon name="calendar" /></button>}
        {onDelete && <button type="button" className="icon-btn danger" title="Delete" aria-label="Delete" onClick={() => onDelete(todo)}><Icon name="trash" /></button>}
      </div>
    </li>
  );
}
