import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';

const user = { id: 'u1', email: 'ada@oreel.test', displayName: 'Ada Obi', handle: 'ada-obi', preferredCurrency: 'NGN', roles: ['customer'] };
const session = { user, accessTokenExpiresAt: '2026-12-15T00:00:00Z' };

describe('AuthService', () => {
  let auth: AuthService;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    auth = TestBed.inject(AuthService);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('signs in with credentials; the session itself stays in HttpOnly cookies', async () => {
    const signedIn = auth.login('ada@oreel.test', 's3cret-pass');

    const req = backend.expectOne({ method: 'POST', url: '/api/v1/auth/login' });
    expect(req.request.body).toEqual({ email: 'ada@oreel.test', password: 's3cret-pass' });
    req.flush(session);

    expect(await signedIn).toEqual(user);
    expect(auth.isSignedIn()).toBe(true);
  });

  it('creates an account and signs straight in', async () => {
    const created = auth.register('Ada Obi', 'ada@oreel.test', 's3cret-pass');

    const req = backend.expectOne({ method: 'POST', url: '/api/v1/auth/register' });
    expect(req.request.body).toEqual({ displayName: 'Ada Obi', email: 'ada@oreel.test', password: 's3cret-pass' });
    req.flush(session);

    await created;
    expect(auth.user()?.displayName).toBe('Ada Obi');
  });

  it('restores an existing session from the cookie', async () => {
    const restored = auth.restore();

    backend.expectOne('/api/v1/me').flush(user);

    expect(await restored).toEqual(user);
    expect(auth.ready()).toBe(true);
  });

  it('treats a missing session as signed out', async () => {
    const restored = auth.restore();

    backend.expectOne('/api/v1/me').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(await restored).toBeNull();
    expect(auth.isSignedIn()).toBe(false);
    expect(auth.ready()).toBe(true);
  });

  it('signs out locally even if the server call fails', async () => {
    const signedIn = auth.login('ada@oreel.test', 's3cret-pass');
    backend.expectOne('/api/v1/auth/login').flush(session);
    await signedIn;

    const signedOut = auth.logout();
    backend.expectOne({ method: 'POST', url: '/api/v1/auth/logout' }).flush(null, { status: 500, statusText: 'Server error' });
    await signedOut;

    expect(auth.user()).toBeNull();
  });

  it('updates the profile', async () => {
    const updated = auth.updateProfile({ preferredCurrency: 'GBP' });

    const req = backend.expectOne({ method: 'PATCH', url: '/api/v1/me' });
    expect(req.request.body).toEqual({ preferredCurrency: 'GBP' });
    req.flush({ ...user, preferredCurrency: 'GBP' });

    expect((await updated).preferredCurrency).toBe('GBP');
    expect(auth.user()?.preferredCurrency).toBe('GBP');
  });
});
