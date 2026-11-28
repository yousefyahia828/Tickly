// Look of each notification type, shared by the notifications page and the header dropdown.
export const NOTIFICATION_TYPES = {
  'todo.duesoon': { icon: 'clock', label: 'Due soon', tone: 'amber' },
  'todo.overdue': { icon: 'alert', label: 'Overdue', tone: 'red' },
  'progress.levelup': { icon: 'star', label: 'Level up', tone: 'green' },
};
export const FALLBACK_TYPE = { icon: 'bell', label: 'Notification', tone: 'neutral' };
export const typeMeta = (type) => NOTIFICATION_TYPES[type] ?? FALLBACK_TYPE;
