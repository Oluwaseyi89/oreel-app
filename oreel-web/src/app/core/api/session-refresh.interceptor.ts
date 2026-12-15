import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { isApiUrl, isAuthUrl } from './api-origin';

/**
 * Access tokens are short-lived. When an API call comes back 401, renew the session once through
 * the refresh cookie and replay the call; if renewal fails the shopper is signed out and the 401
 * surfaces as usual.
 */
export const sessionRefreshInterceptor: HttpInterceptorFn = (req, next) => {
  if (!isApiUrl(req.url) || isAuthUrl(req.url)) return next(req);
  const auth = inject(AuthService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401) return throwError(() => error);
      return auth.refreshSession().pipe(switchMap((renewed) => (renewed ? next(req) : throwError(() => error))));
    }),
  );
};
