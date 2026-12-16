import Icon from '../Icon';
import { parseDevice } from '../../deviceInfo';
import { PATHS } from './deviceLogos';

// Four panes, like the Windows mark.
const WINDOWS = 'M3 5.6 10.6 4.5v7H3zM11.6 4.35 21 3v8.5h-9.4zM3 12.5h7.6v7L3 18.4zM11.6 12.5H21V21l-9.4-1.35z';

// The big tile shows the operating system...
const OS_LOGO = {
  windows: <path d={WINDOWS} />,
  macos: <path d={PATHS.apple} />,
  ios: <path d={PATHS.apple} />,
  android: <path d={PATHS.android} />,
  linux: <path d={PATHS.linux} />,
  chromeos: <path d={PATHS.chrome} />,
};

// ...and the small badge shows the browser.
const BROWSER_LOGO = {
  chrome: <path d={PATHS.chrome} fill="#4C8BF5" />,
  firefox: <path d={PATHS.firefox} fill="#FF7139" />,
  opera: <path d={PATHS.opera} fill="#FF3B4A" />,
  postman: <path d={PATHS.postman} fill="#FF6C37" />,
  curl: <path d={PATHS.curl} fill="#CBD5E1" />,
  edge: <path d="M4.2 13.2h15.6c0-4.3-3-7.7-7.9-7.7-4.8 0-8 3.5-8 8 0 4.5 3.3 7.3 7.6 7.3 2.4 0 4.3-.8 5.7-2.2" fill="none" stroke="#2CC4DC" strokeWidth="2.4" strokeLinecap="round" />,
  safari: (
    <>
      <circle cx="12" cy="12" r="9.2" fill="none" stroke="#3FA9FF" strokeWidth="1.8" />
      <path d="M16.8 7.2 13.9 13.9 10.1 10.1z" fill="#FF4B4B" />
      <path d="M7.2 16.8 10.1 10.1 13.9 13.9z" fill="#E5E7EB" />
    </>
  ),
  samsung: (
    <>
      <circle cx="12" cy="12" r="8.5" fill="none" stroke="#7C93FF" strokeWidth="2" />
      <path d="M3.8 12h16.4M12 3.5c2.6 2.4 2.6 14.6 0 17M12 3.5c-2.6 2.4-2.6 14.6 0 17" fill="none" stroke="#7C93FF" strokeWidth="1.6" />
    </>
  ),
};

export default function DeviceIcon({ name, size = 'md' }) {
  const { label, browserKey, osKey, mobile } = parseDevice(name);
  const logo = OS_LOGO[osKey];
  const badge = BROWSER_LOGO[browserKey];
  return (
    <span className={`device-icon ${size}${mobile ? ' mobile' : ''}`} data-os={osKey ?? 'unknown'} role="img" aria-label={label}>
      <span className="device-tile">
        {logo
          ? <svg className="logo" viewBox="0 0 24 24" aria-hidden="true">{logo}</svg>
          : <Icon name={mobile ? 'phone' : browserKey ? 'globe' : 'monitor'} />}
      </span>
      {badge && <span className="device-badge"><svg viewBox="0 0 24 24" aria-hidden="true">{badge}</svg></span>}
    </span>
  );
}
