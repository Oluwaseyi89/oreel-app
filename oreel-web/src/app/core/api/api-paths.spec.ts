import { API_BASE, apiPath } from './api-paths';
import { isApiUrl, isAuthUrl } from './api-origin';

describe('API paths', () => {
  it('puts every call under the current API version', () => {
    expect(API_BASE).toBe('/api/v1');
    expect(apiPath('catalog/products')).toBe('/api/v1/catalog/products');
    expect(apiPath('/me')).toBe('/api/v1/me');
  });

  it('treats any /api path as an API call, whatever its version', () => {
    expect(isApiUrl('/api/v1/me')).toBe(true);
    expect(isApiUrl('/api/v2/me')).toBe(true);
    expect(isApiUrl('/assets/logo.svg')).toBe(false);
  });

  it('recognises the versioned sign-in endpoints', () => {
    expect(isAuthUrl('/api/v1/auth/refresh')).toBe(true);
    expect(isAuthUrl('https://api.test/api/v1/auth/login')).toBe(true);
    expect(isAuthUrl('/api/v1/me')).toBe(false);
  });
});
