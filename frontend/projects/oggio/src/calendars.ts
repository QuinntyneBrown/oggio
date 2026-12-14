import { provideBrowserGlobalErrorListeners } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { Explore } from './app/explore/explore';

// Public, static entry point. No routing, household providers or API client.
bootstrapApplication(Explore, { providers: [provideBrowserGlobalErrorListeners()] }).catch(
  (error) => console.error(error),
);
