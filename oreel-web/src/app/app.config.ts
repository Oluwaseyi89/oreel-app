import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideClientHydration, withEventReplay } from '@angular/platform-browser';
import { provideRouter, withComponentInputBinding, withInMemoryScrolling, withViewTransitions } from '@angular/router';

import { routes } from './app.routes';
import { apiInterceptor } from './core/api/api.interceptor';
import { sessionRefreshInterceptor } from './core/api/session-refresh.interceptor';
import { AuthService } from './core/auth/auth.service';
import { loadStorefront } from './core/data/storefront.initializer';

/**
 * Data comes from oreel-api through HttpClient. The session lives in HttpOnly cookies set by the
 * API, so no token is ever stored by the app: the interceptors only add the CSRF header and renew
 * an expired session. GET responses made during server rendering are replayed in the browser by
 * the hydration transfer cache instead of being fetched twice.
 */
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withFetch(), withInterceptors([apiInterceptor, sessionRefreshInterceptor])),
    provideRouter(
      routes,
      withComponentInputBinding(),
      withInMemoryScrolling({ scrollPositionRestoration: 'enabled', anchorScrolling: 'enabled' }),
      withViewTransitions(),
    ),
    provideClientHydration(withEventReplay()),
    provideAppInitializer(loadStorefront),
    // Learn who is signed in without holding up the first paint.
    provideAppInitializer(() => void inject(AuthService).restore()),
  ],
};
