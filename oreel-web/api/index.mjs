/**
 * Vercel Node function that serves every request the CDN has no static file for. It hands the
 * request to the Express app from src/server.ts, so server rendering and the /api proxy to
 * oreel-api behave exactly as they do under `npm run serve:ssr:oreel-web`.
 */
export default async function handler(req, res) {
  const { reqHandler } = await import('../dist/oreel-web/server/server.mjs');
  return reqHandler(req, res);
}
