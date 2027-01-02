import { InjectionToken } from '@angular/core';
import { API_BASE } from './api-paths';

/**
 * Where oreel-api lives. Empty in the browser: the app calls same-origin /api, which the dev server
 * and the SSR server proxy to the API, so the SameSite=Strict session cookies always flow.
 * During server-side rendering it is the API's internal address (see app.config.server.ts).
 */
export const API_ORIGIN = new InjectionToken<string>('API_ORIGIN', { factory: () => '' });

/** True for oreel-api calls, whether or not the origin has been applied yet. */
export function isApiUrl(url: string): boolean {
  return pathOf(url).startsWith('/api/');
}

/** True for sign-in, refresh and sign-out calls, which must never trigger a session refresh. */
export function isAuthUrl(url: string): boolean {
  return pathOf(url).startsWith(`${API_BASE}/auth/`);
}

function pathOf(url: string): string {
  try {
    return new URL(url, 'http://relative.invalid').pathname;
  } catch {
    return url;
  }
}
