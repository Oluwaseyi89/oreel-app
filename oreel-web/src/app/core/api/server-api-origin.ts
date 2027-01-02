const LOCAL_API = 'http://localhost:5080';

/**
 * oreel-api's origin for server-side code (SSR data fetching and the /api proxy), read from
 * OREEL_API_URL. Deployments must set it, e.g. OREEL_API_URL=https://oreel-app.onrender.com: on
 * Vercel a missing value stops the server instead of silently calling localhost.
 */
export function serverApiOrigin(env: Record<string, string | undefined>): string {
  const configured = env['OREEL_API_URL']?.trim();
  if (!configured) {
    if (env['VERCEL']) {
      throw new Error("OREEL_API_URL is not set. Set it in the Vercel project to oreel-api's URL, e.g. https://oreel-app.onrender.com.");
    }
    return LOCAL_API;
  }

  let url: URL;
  try {
    url = new URL(configured);
  } catch {
    throw new Error(`OREEL_API_URL must be an absolute URL such as https://oreel-app.onrender.com, not '${configured}'.`);
  }
  if ((url.protocol !== 'https:' && url.protocol !== 'http:') || url.pathname.replace(/\/+$/, '') !== '' || url.search) {
    throw new Error(`OREEL_API_URL must be oreel-api's origin only (scheme and host, no path), not '${configured}'.`);
  }
  return url.origin;
}
