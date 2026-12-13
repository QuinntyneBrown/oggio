import { Service } from '@angular/core';

@Service()
export class Notices {
  pending?: 'success' | 'info';

  take() {
    const notice = this.pending;
    this.pending = undefined;
    return notice;
  }
}
