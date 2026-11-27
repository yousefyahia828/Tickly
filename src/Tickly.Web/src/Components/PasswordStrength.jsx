import { passwordStrength } from '../utils';

// 25% / 50% / 75% / 100% meter shown under a "new password" field.
export default function PasswordStrength({ value }) {
  if (!value) return null;
  const { steps, percent, label, checks } = passwordStrength(value);
  return (
    <div className={`pw-meter level-${steps}`}>
      <div className="pw-bar" role="progressbar" aria-label="Password strength"
        aria-valuemin="0" aria-valuemax="100" aria-valuenow={percent}>
        {[1, 2, 3, 4].map((i) => <span key={i} className={i <= steps ? 'on' : ''} />)}
      </div>
      <p className="pw-head"><strong>{label}</strong><span>{percent}%</span></p>
      <ul className="pw-checks">
        {checks.map((c) => <li key={c.key} className={c.ok ? 'ok' : ''}>{c.label}</li>)}
      </ul>
    </div>
  );
}
