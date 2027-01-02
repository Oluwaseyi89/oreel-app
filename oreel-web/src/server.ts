import {
  AngularNodeAppEngine,
  createNodeRequestHandler,
  isMainModule,
  writeResponseToNodeResponse,
} from '@angular/ssr/node';
import express from 'express';
import { join } from 'node:path';
import { Readable } from 'node:stream';
import type { ReadableStream as WebReadableStream } from 'node:stream/web';
import { serverApiOrigin } from './app/core/api/server-api-origin';

const browserDistFolder = join(import.meta.dirname, '../browser');
const apiOrigin = serverApiOrigin(process.env);

const app = express();
const angularApp = new AngularNodeAppEngine();

/** Headers that describe a single connection and must not be forwarded. */
const HOP_BY_HOP = new Set([
  'connection',
  'keep-alive',
  'proxy-authenticate',
  'proxy-authorization',
  'te',
  'trailer',
  'transfer-encoding',
  'upgrade',
  'host',
]);

/**
 * The visitor's address, which oreel-api uses for rate limiting. On Vercel the edge network records it
 * in x-real-ip (visitors cannot set that header themselves); elsewhere it is the connection's peer.
 * Any X-Forwarded-For the browser sent is replaced, never passed on.
 */
function clientAddress(req: express.Request): string {
  return (process.env['VERCEL'] ? req.get('x-real-ip') : undefined) ?? req.ip ?? '';
}

/**
 * Proxies /api to oreel-api so the browser only ever talks to this origin. That keeps the API's
 * HttpOnly, SameSite=Strict session cookies first-party and avoids CORS entirely.
 */
app.use('/api', (req, res, next) => {
  const headers = new Headers();
  for (const [name, value] of Object.entries(req.headers)) {
    if (value === undefined || HOP_BY_HOP.has(name)) continue;
    headers.set(name, Array.isArray(value) ? value.join(', ') : value);
  }
  headers.set('x-forwarded-for', clientAddress(req));
  headers.set('x-forwarded-proto', req.protocol);
  headers.set('x-forwarded-host', req.get('host') ?? '');

  const hasBody = req.method !== 'GET' && req.method !== 'HEAD';
  const init: RequestInit & { duplex?: 'half' } = { method: req.method, headers, redirect: 'manual' };
  if (hasBody) {
    init.body = Readable.toWeb(req) as unknown as BodyInit;
    init.duplex = 'half';
  }

  fetch(new URL(req.originalUrl, apiOrigin), init)
    .then((upstream) => {
      res.status(upstream.status);
      upstream.headers.forEach((value, name) => {
        // fetch has already decoded the body, so its original encoding and length no longer apply.
        if (HOP_BY_HOP.has(name) || name === 'set-cookie' || name === 'content-encoding' || name === 'content-length') return;
        res.setHeader(name, value);
      });
      const cookies = upstream.headers.getSetCookie();
      if (cookies.length) res.setHeader('set-cookie', cookies);
      if (!upstream.body) return void res.end();
      Readable.fromWeb(upstream.body as unknown as WebReadableStream).pipe(res);
    })
    .catch(next);
});

/**
 * Serve static files from /browser
 */
app.use(
  express.static(browserDistFolder, {
    maxAge: '1y',
    index: false,
    redirect: false,
  }),
);

/**
 * Handle all other requests by rendering the Angular application.
 */
app.use((req, res, next) => {
  angularApp
    .handle(req)
    .then((response) =>
      response ? writeResponseToNodeResponse(response, res) : next(),
    )
    .catch(next);
});

/**
 * Start the server if this module is the main entry point, or it is ran via PM2.
 * The server listens on the port defined by the `PORT` environment variable, or defaults to 4000.
 */
if (isMainModule(import.meta.url) || process.env['pm_id']) {
  const port = process.env['PORT'] || 4000;
  app.listen(port, (error) => {
    if (error) {
      throw error;
    }

    console.log(`Node Express server listening on http://localhost:${port}`);
  });
}

/**
 * Request handler used by the Angular CLI (for dev-server and during build) or Firebase Cloud Functions.
 */
export const reqHandler = createNodeRequestHandler(app);
