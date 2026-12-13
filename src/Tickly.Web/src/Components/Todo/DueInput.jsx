import { useId } from 'react';
import useNow from '../../hooks/useNow';
import Icon from '../Icon';
import {
  DUE_PRESETS, DUE_UNITS, dueMoment, dueRuleMessage, localInputAt, minDueFromNowMs, relativeIn, validateDue,
} from '../../utils';

const dayFormat = new Intl.DateTimeFormat(undefined, { weekday: 'short', month: 'short', day: 'numeric', year: 'numeric' });
const timeFormat = new Intl.DateTimeFormat(undefined, { hour: 'numeric', minute: '2-digit' });

// Picks a due date either as "in 3 hours" (a preset, or an amount and a unit) or as an exact date.
// The card underneath always shows the full date and time the choice lands on, and it keeps moving with the clock.
// `value` / `onChange` hold the state built by initialDue(); `scored` tightens the minimum; `allowKeep` adds
// a "Keep" option for reopening a todo without touching its date.
export default function DueInput({ value, onChange, scored = false, allowKeep = false, error = '' }) {
  const uid = useId();
  const now = useNow();
  const minMs = minDueFromNowMs(scored);
  const set = (patch) => onChange({ ...value, ...patch });

  const moment = dueMoment(value, now);
  // Only judge what the user has actually chosen: an empty picker is not an error yet.
  const problem = error || (moment != null ? validateDue(value, scored, now) : '');
  const empty = moment == null && value.mode !== 'keep';

  return (
    <div className="due-input">
      <div className="due-head">
        <span className="due-label" id={`${uid}-label`}>Due</span>
        <div className="seg due-modes" role="group" aria-labelledby={`${uid}-label`}>
          {allowKeep && (
            <button type="button" className={value.mode === 'keep' ? 'active' : ''} aria-pressed={value.mode === 'keep'} onClick={() => set({ mode: 'keep' })}>Keep</button>
          )}
          <button type="button" className={value.mode === 'in' ? 'active' : ''} aria-pressed={value.mode === 'in'} onClick={() => set({ mode: 'in' })}>Due in</button>
          <button type="button" className={value.mode === 'at' ? 'active' : ''} aria-pressed={value.mode === 'at'} onClick={() => set({ mode: 'at' })}>On date</button>
        </div>
      </div>

      {value.mode === 'in' && (
        <>
          <div className="due-chips" role="radiogroup" aria-labelledby={`${uid}-label`}>
            {DUE_PRESETS.map((preset) => {
              const tooSoon = preset.minutes * 60000 < minMs;
              const active = value.preset === preset.minutes;
              return (
                <button key={preset.minutes} type="button" role="radio" aria-checked={active} disabled={tooSoon}
                  className={`due-chip${active ? ' is-active' : ''}`} title={tooSoon ? dueRuleMessage(scored) : undefined}
                  onClick={() => set({ preset: preset.minutes, amount: '' })}>
                  {preset.label}
                </button>
              );
            })}
          </div>
          <div className={`due-custom${value.preset == null && value.amount ? ' is-active' : ''}`}>
            <label className="due-custom-label" htmlFor={`${uid}-amount`}>Custom</label>
            <input id={`${uid}-amount`} type="number" inputMode="decimal" min="0" step="any" placeholder="e.g. 2.5"
              value={value.amount} onChange={(e) => set({ amount: e.target.value, preset: null })} />
            <div className="seg due-units" role="group" aria-label="Unit">
              {DUE_UNITS.map((unit) => (
                <button key={unit.id} type="button" className={value.unit === unit.id ? 'active' : ''} aria-pressed={value.unit === unit.id}
                  onClick={() => set({ unit: unit.id, ...(value.amount ? { preset: null } : {}) })}>
                  {unit.label}
                </button>
              ))}
            </div>
          </div>
        </>
      )}

      {value.mode === 'at' && (
        <div className="field due-date">
          <input type="datetime-local" aria-label="Due date and time" value={value.at}
            min={localInputAt(minMs, now)} onChange={(e) => set({ at: e.target.value })} />
        </div>
      )}

      <div className={`due-preview${problem ? ' is-invalid' : empty ? ' is-empty' : ''}`} role="status" aria-live="polite">
        <span className="due-preview-icon"><Icon name={problem ? 'alert' : 'calendar'} /></span>
        <div className="due-preview-text">
          {value.mode === 'keep' ? (
            <>
              <span className="due-preview-date">Unchanged</span>
              <strong className="due-preview-time due-preview-note">Keeps its current due date</strong>
            </>
          ) : moment == null ? (
            <>
              <span className="due-preview-date">No due date yet</span>
              <strong className="due-preview-time due-preview-note">{value.mode === 'in' ? 'Pick a duration' : 'Pick a date and time'}</strong>
            </>
          ) : (
            <>
              <span className="due-preview-date">{dayFormat.format(moment)}</span>
              <strong className="due-preview-time">{timeFormat.format(moment)}</strong>
            </>
          )}
        </div>
        {moment != null && !problem && <span className="due-preview-rel">{relativeIn(moment - now)}</span>}
      </div>
      {problem && <p className="field-error" role="alert">{problem}</p>}
    </div>
  );
}
