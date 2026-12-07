import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideClientHydration, withEventReplay } from '@angular/platform-browser';
import { provideRouter, withComponentInputBinding, withInMemoryScrolling, withViewTransitions } from '@angular/router';

import { routes } from './app.routes';

/**
 * Data sources (ProductRepository, PickRepository, OrderRepository, KeyValueStorage)
 * default to their mock/browser implementations via providedIn: 'root'. To switch to
 * oreel-api, provide the HTTP implementations here, e.g.
 *   { provide: ProductRepository, useClass: HttpProductRepository }
 */
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(
      routes,
      withComponentInputBinding(),
      withInMemoryScrolling({ scrollPositionRestoration: 'enabled', anchorScrolling: 'enabled' }),
      withViewTransitions(),
    ),
    provideClientHydration(withEventReplay()),
  ],
};
