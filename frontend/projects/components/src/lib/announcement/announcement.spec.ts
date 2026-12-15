import { TestBed } from '@angular/core/testing';
import { Announcement } from './announcement';

it('waits for the last of several quick changes, and clears at once', async () => {
  vi.useFakeTimers();
  try {
    const f = TestBed.createComponent(Announcement);
    const show = async (message: string, wait: number) => {
      f.componentRef.setInput('message', message);
      f.detectChanges();
      await vi.advanceTimersByTimeAsync(wait);
      f.detectChanges();
      return f.nativeElement.querySelector('[role=status]').textContent;
    };
    expect(await show('3 events found', 300)).toBe('');
    expect(await show('1 event found', 300)).toBe('');
    expect(await show('1 event found', 300)).toBe('1 event found');
    expect(await show('', 0)).toBe('');
  } finally {
    vi.useRealTimers();
  }
});
