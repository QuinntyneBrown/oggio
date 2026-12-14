import { DOCUMENT, Service, inject, signal } from '@angular/core';

export type AppearanceChoice = 'light' | 'dark' | 'system';

/** Also read by the pre-paint script, projects/oggio/public/appearance.js. */
const KEY = 'oggio.appearance';

/** The visitor's theme override (L2-109). CSS follows the device while the choice is Auto. */
@Service()
export class Appearance {
  private readonly root = inject(DOCUMENT).documentElement;
  private readonly choice = signal(this.applied());
  readonly value = this.choice.asReadonly();

  set(choice: AppearanceChoice) {
    this.choice.set(choice);
    if (choice === 'system') delete this.root.dataset['appearance'];
    else this.root.dataset['appearance'] = choice;
    try {
      if (choice === 'system') localStorage.removeItem(KEY);
      else localStorage.setItem(KEY, choice);
    } catch {
      // Blocked storage: the choice still holds for this page.
    }
  }

  private applied(): AppearanceChoice {
    const applied = this.root.dataset['appearance'];
    return applied === 'light' || applied === 'dark' ? applied : 'system';
  }
}
