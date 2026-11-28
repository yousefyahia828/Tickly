import { useEffect, useRef, useState } from 'react';
import useCooldown, { startCooldown } from '../../hooks/useCooldown';
import { useSearchParams } from 'react-router-dom';
import { gsap } from 'gsap';
import { toast } from 'react-toastify';
import { authApi } from '../../api';
import { MOCK } from '../../api/client';
import { DEMO } from '../../api/mock';
import { useAuth } from '../../context/AuthContext';
import useFormErrors from '../../hooks/useFormErrors';
import Icon from '../Icon';
import PasswordStrength from '../PasswordStrength';

const COPY = {
  signin: ['Welcome back', 'Sign in to see your todos'],
  register: ['Create account', 'Start tracking what matters'],
  forgot: ['Reset password', 'We will email you a reset link'],
};
const BUTTON = { signin: 'Sign in', register: 'Create account', forgot: 'Send reset link' };
const EMPTY = { firstName: '', lastName: '', email: '', password: '' };

// Inputs each view really has. Users.EmailNotUnique is a conflict (no field from the API), so it is pinned to the email input.
const KNOWN_FIELDS = {
  signin: ['email', 'password'],
  register: ['firstName', 'lastName', 'email', 'password'],
  forgot: ['email'],
};
const CODE_FIELDS = { 'Users.EmailNotUnique': 'email' };

// This form never navigates (it is a SPA), and Chromium browsers (Chrome, Brave, Edge) only offer to save a password after
// a real form submission. So once the credentials are known to work, submit the same form natively into a hidden iframe.
// The target is about:blank, so nothing is sent anywhere and the page does not move; the browser just sees a successful
// submission and shows its "Save password?" prompt.
function submitToPasswordManager(form) {
  try {
    let sink = document.querySelector('iframe[name="credential-sink"]');
    if (!sink) {
      sink = document.createElement('iframe');
      sink.name = 'credential-sink';
      sink.title = 'credential-sink';
      sink.tabIndex = -1;
      sink.setAttribute('aria-hidden', 'true');
      sink.style.display = 'none';
      document.body.appendChild(sink);
    }
    form.target = 'credential-sink';
    form.action = 'about:blank';
    form.method = 'post';
    form.submit(); // the native submit() does not fire the React onSubmit handler again
  } catch { /* unsupported: the browser's own heuristics still apply */ }
}

function Field({ id, label, icon, right, error, ...input }) {
  return (
    <div className={`form-group ${error ? 'has-error' : ''}`.trim()}>
      {right ? <div className="label-row"><label htmlFor={id}>{label}</label>{right}</div> : <label htmlFor={id}>{label}</label>}
      <div className="input-wrapper">
        <Icon name={icon} className="field-icon" />
        <input id={id} aria-invalid={error ? true : undefined} aria-describedby={error ? `${id}-error` : undefined} {...input} />
      </div>
      {error && <p className="field-error" id={`${id}-error`} role="alert">{error}</p>}
    </div>
  );
}

// Real auth form. The lamp must be on to submit: if it is off, submitting pulls the cord instead.
export default function AuthCard({ lampApi }) {
  const { login, register } = useAuth();
  const [sp] = useSearchParams();
  const [view, setView] = useState(sp.get('view') === 'forgot' ? 'forgot' : 'signin');
  const [form, setForm] = useState(EMPTY);
  const [showPass, setShowPass] = useState(false);
  const [busy, setBusy] = useState(false);
  const { message: error, fields, apply, clear, clearField } = useFormErrors();
  const [notice, setNotice] = useState('');
  const first = useRef(true);
  const resetCooldown = useCooldown('forgot-password', 60);

  useEffect(() => {
    if (first.current) { first.current = false; return; }
    gsap.fromTo('.card-title, .card-subtitle', { opacity: 0.6, y: -4 }, { opacity: 1, y: 0, duration: 0.3, ease: 'power2.out' });
  }, [view]);

  const set = (key) => (e) => { setForm((f) => ({ ...f, [key]: e.target.value })); clearField(key); };
  const go = (next) => { setView(next); clear(); setNotice(''); };

  const onSubmit = async (e) => {
    e.preventDefault();
    const formEl = e.currentTarget;
    if (!lampApi.current?.isOn()) { lampApi.current?.pull(); return; }
    if (view === 'forgot' && resetCooldown.active) return;
    setBusy(true); clear(); setNotice('');
    try {
      if (view === 'signin') {
        const me = await login(form.email, form.password);
        submitToPasswordManager(formEl);
        toast.success(`Welcome back, ${me.firstName}`);
      } else if (view === 'register') {
        const me = await register(form);
        startCooldown(`verify-email:${form.email.toLowerCase()}`, 60); // sign-up already sent the verification email
        submitToPasswordManager(formEl);
        toast.success(`Welcome, ${me.firstName}! Check your email to verify your account. If you can’t find it, look in your Spam folder.`);
      } else {
        await authApi.forgotPassword(form.email);
        resetCooldown.start();
        setNotice('If that email has an account, a reset link is on its way.');
        toast.info('If that email has an account, a reset link is on its way.');
      }
    } catch (err) {
      apply(err, { knownFields: KNOWN_FIELDS[view], codeFields: CODE_FIELDS });
    } finally {
      setBusy(false);
    }
  };

  const [title, subtitle] = COPY[view];
  return (
    <div className="form-stage">
      <div className="login-card" id="loginCard">
        <div className="card-header">
          <h1 className="card-title">{title}</h1>
          <p className="card-subtitle">{subtitle}</p>
        </div>

        {view !== 'forgot' && (
          <div className="auth-tabs" data-active={view}>
            <button type="button" className={`auth-tab ${view === 'signin' ? 'active' : ''}`} onClick={() => go('signin')}>Sign in</button>
            <button type="button" className={`auth-tab ${view === 'register' ? 'active' : ''}`} onClick={() => go('register')}>Sign up</button>
            <div className="tab-slider" />
          </div>
        )}

        <form className="auth-form" method="post" onSubmit={onSubmit} autoComplete="on" noValidate={view !== 'signin'}>
          {view === 'register' && (
            <div className="name-row">
              <Field id="firstName" name="firstName" label="First name" icon="user" type="text" autoComplete="given-name"
                placeholder="First name" value={form.firstName} onChange={set('firstName')} error={fields.firstName} />
              <Field id="lastName" name="lastName" label="Last name" icon="user" type="text" autoComplete="family-name"
                placeholder="Last name" value={form.lastName} onChange={set('lastName')} error={fields.lastName} />
            </div>
          )}

          <Field id="email" name="email" label="Email" icon="mail" type="email" autoComplete={view === 'forgot' ? 'email' : 'username'} required={view === 'signin'}
            placeholder="you@example.com" value={form.email} onChange={set('email')} error={fields.email} />

          {view !== 'forgot' && (
            <div className={`form-group ${fields.password ? 'has-error' : ''}`.trim()}>
              <div className="label-row">
                <label htmlFor="password">Password</label>
                {view === 'signin' && <button type="button" className="forgot-link link-btn" onClick={() => go('forgot')}>Forgot?</button>}
              </div>
              <div className="input-wrapper">
                <Icon name="lock" className="field-icon" />
                <input id="password" name="password" required={view === 'signin'} type={showPass ? 'text' : 'password'} placeholder="Enter password"
                  aria-invalid={fields.password ? true : undefined} aria-describedby={fields.password ? 'password-error' : undefined}
                  autoComplete={view === 'signin' ? 'current-password' : 'new-password'}
                  value={form.password} onChange={set('password')} />
                <button type="button" className="eye-toggle" aria-label="Toggle password visibility" onClick={() => setShowPass((s) => !s)}>
                  <Icon name={showPass ? 'eyeOff' : 'eye'} className="eye-icon" />
                </button>
              </div>
              {fields.password && <p className="field-error" id="password-error" role="alert">{fields.password}</p>}
            </div>
          )}

          {view === 'register' && <PasswordStrength value={form.password} />}

          {MOCK && view === 'signin' && (
            <p className="form-notice">
              Demo mode, no backend needed.{' '}
              <button type="button" className="link-btn" onClick={() => setForm((f) => ({ ...f, email: DEMO.email, password: DEMO.password }))}>Use the demo account</button>
            </p>
          )}

          {error && <p className="form-error" role="alert">{error}</p>}
          {notice && <p className="form-notice" role="status">{notice}</p>}

          <button className="submit-btn" type="submit" disabled={busy || (view === 'forgot' && resetCooldown.active)}>
            <span className="btn-glow-layer" />
            <span className={`btn-content ${busy ? 'hidden' : ''}`}>
              <span className="btn-text">{view === 'forgot' && resetCooldown.active ? `Resend in ${resetCooldown.left}s` : BUTTON[view]}</span>
              <Icon name="arrow" className="btn-arrow" />
            </span>
            <div className={`btn-spinner ${busy ? '' : 'hidden'}`} />
          </button>

          {view === 'forgot' && (
            <button type="button" className="link-btn center-link" onClick={() => go('signin')}>Back to sign in</button>
          )}
        </form>
      </div>
    </div>
  );
}
