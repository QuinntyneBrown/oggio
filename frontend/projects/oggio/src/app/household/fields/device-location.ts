import { DestroyRef, inject, signal } from '@angular/core';
import { FAMILY } from '@oggio/api';

/** Short-lived preview. Only the rounded point is ever sent to the API. */
export class DeviceLocation {
  private readonly api = inject(FAMILY);
  private readonly lifetime = inject(DestroyRef);
  readonly supported = !!navigator.geolocation;
  readonly pending = signal(false);
  /** What to do instead when the device did not help. */
  readonly advice = signal('');
  readonly found = signal<{ point: string[]; name: string } | undefined>(undefined);
  /** The request whose answer still counts. */
  private request?: AbortSignal;

  /** Forget the device's answer. A request that is still open no longer counts. */
  clear() {
    this.request = undefined;
    this.pending.set(false);
    this.advice.set('');
    this.found.set(undefined);
  }

  async locate() {
    if (this.pending() || !this.supported) return;
    this.clear();
    this.pending.set(true);
    // Cover permission prompts and preview lookup with the same ten-second deadline.
    const deadline = (this.request = AbortSignal.timeout(10000));
    const current = () => this.request === deadline && !this.lifetime.destroyed;
    let lookingUpCity = false;
    const timeout = new Promise<never>((_, reject) =>
      deadline.addEventListener('abort', reject, { once: true }),
    );
    try {
      const position = new Promise<GeolocationPosition>((resolve, reject) => {
        navigator.geolocation.getCurrentPosition(resolve, reject, { timeout: 10000 });
      });
      const { coords } = await Promise.race([position, timeout]);
      if (!current()) return;
      const point = [
        coords.latitude.toFixed(2),
        coords.longitude.toFixed(2),
        Intl.DateTimeFormat().resolvedOptions().timeZone,
      ];
      lookingUpCity = true;
      const name = await Promise.race([this.api.previewLocation(point), timeout]);
      if (current()) this.found.set({ point, name });
    } catch {
      if (current())
        this.advice.set(
          lookingUpCity && !deadline.aborted
            ? 'Couldn’t find your location. Try again or enter a city or postal code.'
            : "Your browser didn't share a location. Type your city instead — it works just as well.",
        );
    } finally {
      if (current()) this.pending.set(false);
    }
  }
}
