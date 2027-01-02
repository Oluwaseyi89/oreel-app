/**
 * oreel-api's URL version. Every call is built with apiPath, so moving to a new API version is a
 * one-line change here (the proxies forward all of /api, whatever the version).
 */
export const API_VERSION = 'v1';

export const API_BASE = `/api/${API_VERSION}`;

/** `apiPath('catalog/products')` → `/api/v1/catalog/products`. */
export function apiPath(path: string): string {
  return `${API_BASE}/${path.replace(/^\/+/, '')}`;
}
