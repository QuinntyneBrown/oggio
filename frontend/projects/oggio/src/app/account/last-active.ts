/** L2-199: how long ago a device was last used, in whole units and never abbreviated. */
export function lastActive(at: string, current: boolean, now = Date.now()) {
  const minutes = Math.floor((now - Date.parse(at)) / 60_000);
  // A clock difference that puts the time in the future reads as now.
  if (current || !(minutes >= 5)) return 'Active now';
  if (minutes < 60) return `${minutes} minutes ago`;
  const [n, unit] =
    minutes < 24 * 60 ? [Math.floor(minutes / 60), 'hour'] : [Math.floor(minutes / 1440), 'day'];
  return `${n} ${unit}${n === 1 ? '' : 's'} ago`;
}
