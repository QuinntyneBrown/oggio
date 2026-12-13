let serial = 0;
export function uniqueId() {
  return 'og-control-' + ++serial;
}
