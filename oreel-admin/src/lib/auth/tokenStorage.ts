// Placeholder token storage — replaced with real access/refresh token handling
// once oreel-api's Identity module (feature/identity-openiddict-jwt-issuance) lands.
const ACCESS_TOKEN_KEY = 'oreel_admin_access_token';

export const tokenStorage = {
  get: () => localStorage.getItem(ACCESS_TOKEN_KEY),
  set: (token: string) => localStorage.setItem(ACCESS_TOKEN_KEY, token),
  clear: () => localStorage.removeItem(ACCESS_TOKEN_KEY),
};
