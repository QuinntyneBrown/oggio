import type { Page } from '@playwright/test';

interface Browser {
  permission?: NotificationPermission;
  /** What the visitor answers the prompt with; 'wait' leaves it open. */
  answer?: NotificationPermission | 'wait';
  subscribed?: boolean;
  supported?: boolean;
}

export const endpoint = 'https://fcm.googleapis.com/fcm/send/fictional';

/** Stands in for the browser's Notification, service worker and Push objects. */
export async function pushBrowser(page: Page, options: Browser = {}) {
  await page.addInitScript(
    ({
      permission = 'default',
      answer = 'granted',
      subscribed = false,
      supported = true,
      endpoint,
    }) => {
      const log: string[] = [];
      Object.assign(window, { pushLog: log });
      if (!supported) {
        delete (window as { PushManager?: unknown }).PushManager;
        return;
      }
      let state = permission;
      let held = subscribed;
      Object.defineProperty(window, 'Notification', {
        value: {
          get permission() {
            return state;
          },
          requestPermission: () => {
            log.push('asked');
            if (answer === 'wait') return new Promise(() => {});
            state = answer;
            return Promise.resolve(answer);
          },
        },
      });
      const subscription = () => ({
        endpoint,
        toJSON: () => ({ endpoint, keys: { p256dh: 'P'.repeat(87), auth: 'A'.repeat(22) } }),
        unsubscribe: async () => {
          held = false;
          log.push('unsubscribed');
          return true;
        },
      });
      const registration = {
        pushManager: {
          getSubscription: async () => (held ? subscription() : null),
          subscribe: async () => {
            held = true;
            log.push('subscribed');
            return subscription();
          },
        },
      };
      Object.defineProperty(navigator, 'serviceWorker', {
        value: {
          register: async (url: string) => {
            log.push('registered ' + url);
            return registration;
          },
          ready: Promise.resolve(registration),
          getRegistration: async () => registration,
        },
      });
    },
    { ...options, endpoint },
  );
}
