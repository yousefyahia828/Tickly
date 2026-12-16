// The API describes a session's device as text, e.g. "Chrome on Windows" (DeviceNameParser on the API side),
// "curl" when only the client is known, or "Unknown device". This turns that text into keys for the icons.
const OS_KEYS = { Windows: 'windows', macOS: 'macos', iOS: 'ios', Android: 'android', Linux: 'linux', ChromeOS: 'chromeos' };
const BROWSER_KEYS = {
  Edge: 'edge', Opera: 'opera', 'Samsung Internet': 'samsung', Firefox: 'firefox',
  Chrome: 'chrome', Safari: 'safari', Postman: 'postman', curl: 'curl',
};

export function parseDevice(deviceName) {
  const label = String(deviceName ?? '').trim() || 'Unknown device';
  const at = label.lastIndexOf(' on ');
  const browser = at > 0 ? label.slice(0, at) : (BROWSER_KEYS[label] ? label : null);
  const os = at > 0 ? label.slice(at + 4) : null;
  const osKey = OS_KEYS[os] ?? null;
  return {
    label,
    browser,
    os,
    osKey,
    browserKey: BROWSER_KEYS[browser] ?? null,
    mobile: osKey === 'ios' || osKey === 'android',
  };
}
