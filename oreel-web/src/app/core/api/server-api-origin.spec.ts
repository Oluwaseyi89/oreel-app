import { serverApiOrigin } from './server-api-origin';

describe('serverApiOrigin', () => {
  it('uses OREEL_API_URL, without a trailing slash', () => {
    expect(serverApiOrigin({ OREEL_API_URL: 'https://oreel-app.onrender.com/' })).toBe('https://oreel-app.onrender.com');
    expect(serverApiOrigin({ OREEL_API_URL: ' https://oreel-app.onrender.com ' })).toBe('https://oreel-app.onrender.com');
  });

  it('falls back to the local API in development', () => {
    expect(serverApiOrigin({})).toBe('http://localhost:5080');
  });

  it('refuses to start on Vercel without OREEL_API_URL, rather than calling localhost', () => {
    expect(() => serverApiOrigin({ VERCEL: '1' })).toThrow(/OREEL_API_URL/);
  });

  it.each(['oreel-app.onrender.com', 'ftp://oreel-app.onrender.com', 'https://oreel-app.onrender.com/api'])(
    'rejects %s: it must be the API origin only',
    (value) => {
      expect(() => serverApiOrigin({ OREEL_API_URL: value })).toThrow(/OREEL_API_URL/);
    },
  );
});
