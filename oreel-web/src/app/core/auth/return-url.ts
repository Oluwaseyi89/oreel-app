const FALLBACK = '/profile';

/**
 * Where to go after signing in. Only same-app paths are honoured, so a crafted ?returnUrl= cannot
 * bounce a freshly signed-in shopper to another site.
 */
export function safeReturnUrl(value: string | null | undefined): string {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.includes('\\')) return FALLBACK;
  return value;
}
