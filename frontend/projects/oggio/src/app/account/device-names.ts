/** L2-202: the other devices in list order, equal names once with a count. */
export function deviceNames(names: string[]) {
  const counts = new Map<string, number>();
  for (const name of names) counts.set(name, (counts.get(name) ?? 0) + 1);
  const all = [...counts].map(([name, n]) => (n > 1 ? `${name} (${n})` : name));
  if (all.length < 2) return all[0] ?? '';
  if (all.length < 4) return `${all.slice(0, -1).join(', ')} and ${all.at(-1)}`;
  // Past three names, the first two stand for the rest, which are counted by device.
  const [first, second] = [...counts.values()];
  return `${all[0]}, ${all[1]} and ${names.length - first - second} more`;
}
