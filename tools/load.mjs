// Send a steady rate of requests for one area's events to a running Oggio site.
// node tools/load.mjs "https://example.org/api/events?area=greater-toronto" [requests per second] [seconds]
const [address, rate = '50', length = '300'] = process.argv.slice(2);
const [perSecond, seconds] = [Number(rate), Number(length)];
if (!address || !(perSecond > 0) || !(seconds > 0)) {
  console.error('Use node tools/load.mjs <address of an area> [requests per second] [seconds]');
  process.exit(2);
}
const url = new URL(address);
// Household responses are private and never cached. Do not aim load at them.
if (url.pathname !== '/api/events' || !/^\?area=[a-z-]+$/.test(url.search)) {
  console.error('Choose the events in one area, such as /api/events?area=greater-toronto.');
  process.exit(2);
}
const times = [];
const edge = {};
let failed = 0;
async function request(due) {
  try {
    const response = await fetch(url, { signal: AbortSignal.timeout(30000) });
    await response.arrayBuffer();
    if (!response.ok) failed++;
    const status = response.headers.get('cf-cache-status') ?? 'none';
    edge[status] = (edge[status] ?? 0) + 1;
  } catch {
    failed++;
  }
  // Measure from the planned start so that a backlog counts as waiting time.
  times.push(performance.now() - due);
}
await request(performance.now()); // Warm the connection and cache.
console.log(`First request ${times.pop().toFixed(0)} ms`);
const start = performance.now();
const pending = [];
for (let i = 0; i < perSecond * seconds; i++) {
  const due = start + (i * 1000) / perSecond;
  const wait = due - performance.now();
  if (wait > 0) await new Promise((done) => setTimeout(done, wait));
  pending.push(request(due));
}
await Promise.all(pending);
times.sort((a, b) => a - b);
const at = (part) => times[Math.ceil(times.length * part) - 1].toFixed(1);
console.log(`${times.length} requests, ${failed} failed, p50 ${at(0.5)} ms, p95 ${at(0.95)} ms, max ${at(1)} ms`);
console.log('Edge cache', edge);
process.exitCode = failed || Number(at(0.95)) >= 200 ? 1 : 0;
