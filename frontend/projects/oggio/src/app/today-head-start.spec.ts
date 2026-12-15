// Acceptance Test
// Traces to: L2-099
// Description: Start Today's request beside the household check and hand it to the page once.
import { HttpBackend, HttpEvent, HttpRequest, HttpResponse } from '@angular/common/http';
import { of } from 'rxjs';
import { startToday, todayHeadStart } from './today-head-start';

function backend() {
  const sent: string[] = [];
  const handler = {
    handle: (request: HttpRequest<unknown>) => {
      sent.push(request.url);
      return of(new HttpResponse({ body: { from: 'head start' } }) as HttpEvent<unknown>);
    },
  } as HttpBackend;
  return { sent, handler };
}
const page = new HttpRequest('GET', '/api/today');
const next = (request: HttpRequest<unknown>) => of(new HttpResponse({ body: { from: request.url + ' via next' } }) as HttpEvent<unknown>);
const bodyOf = async (events: ReturnType<typeof todayHeadStart>) =>
  new Promise((resolve) => events.subscribe((e) => e instanceof HttpResponse && resolve(e.body)));

describe('Today head start', () => {
  it('serves the early request to the page once, then sends later requests normally', async () => {
    const { sent, handler } = backend();
    startToday(handler);
    expect(sent).toEqual(['/api/today']);
    expect(await bodyOf(todayHeadStart(page, next))).toEqual({ from: 'head start' });
    expect(await bodyOf(todayHeadStart(page, next))).toEqual({ from: '/api/today via next' });
  });

  it('leaves other requests alone', async () => {
    const { handler } = backend();
    startToday(handler);
    const other = new HttpRequest('GET', '/api/household');
    expect(await bodyOf(todayHeadStart(other, next))).toEqual({ from: '/api/household via next' });
    await bodyOf(todayHeadStart(page, next));
  });
});
