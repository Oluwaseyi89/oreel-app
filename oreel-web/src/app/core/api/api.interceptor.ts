import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { API_ORIGIN } from './api-origin';

/** Header oreel-api requires on cookie-authenticated writes; cross-site pages cannot add it. */
export const CSRF_HEADER = 'X-Oreel-Csrf';

/**
 * Prepares every oreel-api call: resolves the API origin (needed during SSR), sends the HttpOnly
 * session cookies, and adds the CSRF header. Tokens are never read or attached by script.
 */
export const apiInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.startsWith('/api/')) return next(req);
  const origin = inject(API_ORIGIN);
  return next(
    req.clone({
      url: `${origin}${req.url}`,
      withCredentials: true,
      setHeaders: { [CSRF_HEADER]: '1' },
    }),
  );
};
