import { HttpClient, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService } from '../auth/auth.service';
import { sessionRefreshInterceptor } from './session-refresh.interceptor';

const user = { id: 'u1', email: 'ada@oreel.test', displayName: 'Ada Obi', handle: 'ada-obi', preferredCurrency: 'USD', roles: ['customer'] };

describe('sessionRefreshInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let auth: AuthService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([sessionRefreshInterceptor])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => backend.verify());

  it('refreshes an expired session once and retries the request', () => {
    let body: unknown;
    http.get('/api/v1/orders').subscribe((b) => (body = b));

    backend.expectOne('/api/v1/orders').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne({ method: 'POST', url: '/api/v1/auth/refresh' }).flush({ user, accessTokenExpiresAt: '2026-12-15T00:00:00Z' });
    backend.expectOne('/api/v1/orders').flush({ items: [] });

    expect(body).toEqual({ items: [] });
    expect(auth.user()?.id).toBe('u1');
  });

  it('shares one refresh between concurrent failures', () => {
    http.get('/api/v1/orders').subscribe();
    http.get('/api/v1/me/wishlist').subscribe();

    backend.expectOne('/api/v1/orders').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne('/api/v1/me/wishlist').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne('/api/v1/auth/refresh').flush({ user, accessTokenExpiresAt: '2026-12-15T00:00:00Z' });
    backend.expectOne('/api/v1/orders').flush({});
    backend.expectOne('/api/v1/me/wishlist').flush([]);
  });

  it('signs out and surfaces the 401 when the session cannot be refreshed', () => {
    let error: HttpErrorResponse | undefined;
    http.get('/api/v1/orders').subscribe({ error: (e) => (error = e) });

    backend.expectOne('/api/v1/orders').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne('/api/v1/auth/refresh').flush({ code: 'identity.refresh_token_invalid' }, { status: 401, statusText: 'Unauthorized' });

    expect(error?.status).toBe(401);
    expect(auth.isSignedIn()).toBe(false);
  });

  it('never tries to refresh the auth endpoints themselves', () => {
    let error: HttpErrorResponse | undefined;
    http.post('/api/v1/auth/login', {}).subscribe({ error: (e) => (error = e) });

    backend.expectOne('/api/v1/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(error?.status).toBe(401);
  });
});
