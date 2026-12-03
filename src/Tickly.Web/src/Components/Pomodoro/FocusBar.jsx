import { usePomodoro } from '../../context/PomodoroContext';
import Icon from '../Icon';
import { formatClock } from './clock';

// Countdown shown in the top bar on every page while a session or a break is running.
export default function FocusBar() {
  const { state, remainingMs, progress, title, cancel } = usePomodoro();
  if (state === 'Idle') return null;

  const focusing = state === 'Focusing';
  const onCancel = () => {
    if (window.confirm('Cancel this focus session? You will not get a break.')) cancel();
  };

  return (
    <div className={`focus-pill ${focusing ? 'is-focus' : 'is-break'}`} style={{ '--p': progress }} role="timer"
      aria-label={focusing ? 'Focus session' : 'Break'}>
      <Icon name="timer" />
      <span className="focus-time">{formatClock(remainingMs)}</span>
      <span className="focus-label">{focusing ? (title || 'Focus') : 'Break'}</span>
      {focusing && (
        <button type="button" className="icon-btn" aria-label="Cancel focus session" title="Cancel session" onClick={onCancel}>
          <Icon name="x" />
        </button>
      )}
    </div>
  );
}
