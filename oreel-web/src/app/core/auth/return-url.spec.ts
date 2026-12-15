import { safeReturnUrl } from './return-url';

describe('safeReturnUrl', () => {
  it('keeps in-app paths', () => {
    expect(safeReturnUrl('/checkout?payment=card')).toBe('/checkout?payment=card');
  });

  it.each([null, '', 'https://evil.test', '//evil.test/x', '/\\evil.test', 'javascript:alert(1)'])('falls back for %s', (value) => {
    expect(safeReturnUrl(value)).toBe('/profile');
  });
});
