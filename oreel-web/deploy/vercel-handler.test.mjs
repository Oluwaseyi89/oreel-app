// Checks the Vercel function against the production build: run `npm run build` first.
import assert from 'node:assert/strict';
import { createServer, request } from 'node:http';
import { after, before, describe, it } from 'node:test';

/** fetch() drops a custom Host header, so page requests use node:http to present a real hostname. */
const get = (url, host) =>
  new Promise((resolve, reject) => {
    request(url, { headers: { host } }, (res) => {
      let body = '';
      res.setEncoding('utf8').on('data', (chunk) => (body += chunk)).on('end', () => resolve({ status: res.statusCode, body }));
    }).on('error', reject).end();
  });

const listen = (server) => new Promise((resolve) => server.listen(0, '127.0.0.1', () => resolve(server.address().port)));

describe('Vercel function', () => {
  let upstream;
  let site;
  let base;
  const seen = [];

  before(async () => {
    // Stands in for oreel-api on Render.
    upstream = createServer((req, res) => {
      seen.push({ url: req.url, csrf: req.headers['x-oreel-csrf'], forwardedFor: req.headers['x-forwarded-for'] });
      if (req.url === '/api/v1/auth/login') {
        res.setHeader('set-cookie', ['oreel_at=a; Path=/api; Secure; HttpOnly; SameSite=Strict', 'oreel_rt=r; Path=/api/auth; Secure; HttpOnly; SameSite=Strict']);
        res.setHeader('content-type', 'application/json');
        return res.end('{"user":{"displayName":"Ada"}}');
      }
      res.statusCode = 404;
      res.end();
    });
    process.env.VERCEL = '1';
    process.env.OREEL_API_URL = `http://127.0.0.1:${await listen(upstream)}`;

    const { default: handler } = await import('../api/index.mjs');
    site = createServer(handler);
    base = `http://127.0.0.1:${await listen(site)}`;
  });

  after(() => {
    site?.close();
    upstream?.close();
  });

  it('renders storefront pages on the server for a vercel.app host', async () => {
    const res = await get(`${base}/`, 'oreel-web.vercel.app');

    assert.equal(res.status, 200);
    assert.match(res.body, /ng-server-context="ssr"/);
  });

  it('refuses hosts that are not allowed', async () => {
    const res = await get(`${base}/`, 'evil.test');

    assert.equal(res.status, 400);
  });

  it('proxies /api to oreel-api and passes the session cookies through', async () => {
    const res = await fetch(`${base}/api/v1/auth/login`, {
      method: 'POST',
      headers: { host: 'oreel-web.vercel.app', 'content-type': 'application/json', 'x-oreel-csrf': '1' },
      body: '{"email":"a@oreel.test","password":"x"}',
    });

    assert.equal(res.status, 200);
    assert.deepEqual((await res.json()).user, { displayName: 'Ada' });
    assert.equal(res.headers.getSetCookie().length, 2);
    assert.ok(seen.some((r) => r.url === '/api/v1/auth/login' && r.csrf === '1'));
  });

  it("forwards the visitor address Vercel reports, not one the browser made up", async () => {
    await fetch(`${base}/api/v1/auth/me-address-check`, {
      headers: { 'x-real-ip': '198.51.100.7', 'x-forwarded-for': '6.6.6.6' },
    });

    assert.equal(seen.find((r) => r.url === '/api/v1/auth/me-address-check')?.forwardedFor, '198.51.100.7');
  });
});
