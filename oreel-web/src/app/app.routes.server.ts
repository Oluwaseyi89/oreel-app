import { RenderMode, ServerRoute } from '@angular/ssr';

/**
 * Storefront pages render on the server per request, so prices and stock are always current.
 * Personal pages render in the browser: the session cookie never leaves the shopper's device.
 */
const PERSONAL_PAGES = ['cart', 'checkout', 'checkout/sandbox/:reference', 'orders', 'wishlist', 'profile', 'sign-in', 'join'];

export const serverRoutes: ServerRoute[] = [
  ...PERSONAL_PAGES.map((path) => ({ path, renderMode: RenderMode.Client }) satisfies ServerRoute),
  { path: '**', renderMode: RenderMode.Server },
];
