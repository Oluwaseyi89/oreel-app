import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_ORIGIN } from './api-origin';
import { apiInterceptor } from './api.interceptor';

describe('apiInterceptor', () => {
  const setup = (origin?: string) => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        ...(origin === undefined ? [] : [{ provide: API_ORIGIN, useValue: origin }]),
      ],
    });
    return { http: TestBed.inject(HttpClient), backend: TestBed.inject(HttpTestingController) };
  };

  it('sends API calls with credentials and the CSRF header', () => {
    const { http, backend } = setup();

    http.get('/api/v1/me').subscribe();

    const req = backend.expectOne('/api/v1/me');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.headers.get('X-Oreel-Csrf')).toBe('1');
  });

  it('points API calls at the configured origin (server-side rendering)', () => {
    const { http, backend } = setup('http://api.internal:5080');

    http.get('/api/v1/catalog/departments').subscribe();

    backend.expectOne('http://api.internal:5080/api/v1/catalog/departments');
  });

  it('leaves other requests untouched', () => {
    const { http, backend } = setup('http://api.internal:5080');

    http.get('/assets/logo.svg').subscribe();

    const req = backend.expectOne('/assets/logo.svg');
    expect(req.request.withCredentials).toBe(false);
    expect(req.request.headers.has('X-Oreel-Csrf')).toBe(false);
  });
});
