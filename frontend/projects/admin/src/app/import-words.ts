const clock: Intl.DateTimeFormatOptions = { hour: 'numeric', minute: '2-digit' };

export function fileSize(bytes: number) {
  return bytes < 1048576 ? `${Math.ceil(bytes / 1024)} KB` : `${(bytes / 1048576).toFixed(1)} MB`;
}

/** "Today, 8:52 a.m." or "Jun 13, 8:52 a.m.", with the year when it is another one. */
export function uploadedAt(at: string, now = new Date()) {
  const date = new Date(at);
  const day =
    date.toDateString() === now.toDateString()
      ? 'Today'
      : date.toLocaleDateString('en-CA', {
          month: 'short',
          day: 'numeric',
          year: date.getFullYear() === now.getFullYear() ? undefined : 'numeric',
        });
  return `${day}, ${date.toLocaleTimeString('en-CA', clock)}`;
}
