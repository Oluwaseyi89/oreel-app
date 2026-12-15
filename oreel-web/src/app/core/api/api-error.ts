import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from './api.models';

/** A message fit to show a shopper, taken from the API's ProblemDetails when there is one. */
export function apiErrorMessage(error: unknown, fallback = 'Something went wrong. Please try again.'): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  if (error.status === 0) return "We couldn't reach Oreel. Check your connection and try again.";
  const problem = error.error as ProblemDetails | null;
  return problem?.detail || problem?.title || fallback;
}

/** The API's stable error code (e.g. orders.cart.empty), for branching on specific failures. */
export function apiErrorCode(error: unknown): string | undefined {
  return error instanceof HttpErrorResponse ? (error.error as ProblemDetails | null)?.code : undefined;
}
