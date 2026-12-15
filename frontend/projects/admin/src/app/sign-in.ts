import { NgOptimizedImage } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Alert, BrandMark, Button, Icon, PageHeading, Toast } from '@oggio/components';
import { homePick } from '@oggio/api';
import { AdminApi } from './admin-api';

@Component({
  selector: 'og-sign-in',
  imports: [Alert, BrandMark, Button, Icon, PageHeading, Toast, NgOptimizedImage],
  templateUrl: './sign-in.html',
  styleUrl: './sign-in.scss',
  host: { '(window:pageshow)': 'waiting.set(false)' },
})
export class SignIn {
  private readonly api = inject(AdminApi);
  private readonly router = inject(Router);
  protected readonly session = this.api.session;
  protected readonly pick = homePick();
  protected readonly state = inject(ActivatedRoute).snapshot.queryParamMap.get('state');
  protected readonly waiting = signal(false);
  protected readonly unavailable = signal(false);
  constructor() {
    void this.check();
  }
  protected async check() {
    this.unavailable.set(false);
    try {
      if ((await this.api.identify()).me)
        await this.router.navigateByUrl('/events', { replaceUrl: true });
    } catch {
      this.unavailable.set(true);
    }
  }
  protected signIn() {
    this.waiting.set(true);
    location.assign('/api/admin/google');
  }
}
