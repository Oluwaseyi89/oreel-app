// Checks the Vercel function against the production build: run `npm run build` first.
import assert from 'node:assert/strict';
import { createServer } from 'node:http';
import { after, before, describe, it } from 'node:test';

const listen = (server) => new Promise((resolve) => server.listen(0, '127.0.0.1', () => resolve(server.address().port)));

describe('Vercel function', () => {
  let upstream;
  let site;
  let base;
  const seen = [];

  before(async () => {
    // Stands in for oreel-api on Render.
    upstream = createServer((req, res) => {
      seen.push({ url: req.url, csrf: req.headers['x-oreel-csrf'] });
      if (req.url === '/api/auth/login') {
        res.setHeader('set-cookie', ['oreel_at=a; Path=/api; Secure; HttpOnly; SameSite=Strict', 'oreel_rt=r; Path=/api/auth; Secure; HttpOnly; SameSite=Strict']);
        res.setHeader('content-type', 'application/json');
        return res.end('{"user":{"displayName":"Ada"}}');
      }
      res.statusCode = 404;
      res.end();
    });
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
    const res = await fetch(`${base}/`, { headers: { host: 'oreel-web.vercel.app' } });

    assert.equal(res.status, 200);
    assert.match(await res.text(), /ng-server-context="ssr"/);
  });

  it('proxies /api to oreel-api and passes the session cookies through', async () => {
    const res = await fetch(`${base}/api/auth/login`, {
      method: 'POST',
      headers: { host: 'oreel-web.vercel.app', 'content-type': 'application/json', 'x-oreel-csrf': '1' },
      body: '{"email":"a@oreel.test","password":"x"}',
    });

    assert.equal(res.status, 200);
    assert.deepEqual((await res.json()).user, { displayName: 'Ada' });
    assert.equal(res.headers.getSetCookie().length, 2);
    assert.ok(seen.some((r) => r.url === '/api/auth/login' && r.csrf === '1'));
  });
});
