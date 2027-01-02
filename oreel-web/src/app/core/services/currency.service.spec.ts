import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AuthService, UserProfile } from '../auth/auth.service';
import { KeyValueStorage, MemoryKeyValueStorage } from '../storage/key-value-storage';
import { CurrencyService } from './currency.service';

describe('CurrencyService', () => {
  const user = signal<UserProfile | null>(null);
  let currency: CurrencyService;
  let backend: HttpTestingController;

  beforeEach(() => {
    user.set(null);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: KeyValueStorage, useClass: MemoryKeyValueStorage },
        { provide: AuthService, useValue: { user } },
      ],
    });
    currency = TestBed.inject(CurrencyService);
    backend = TestBed.inject(HttpTestingController);
  });

  it('converts with the live exchange rates from the API', async () => {
    const loaded = currency.loadRates();
    backend.expectOne('/api/v1/fx-rates').flush([
      { currency: 'USD', ratePerUsd: 1, updatedAt: '2026-12-15T00:00:00Z' },
      { currency: 'NGN', ratePerUsd: 1600, updatedAt: '2026-12-15T00:00:00Z' },
    ]);
    await loaded;

    expect(currency.rate('NGN')).toBe(1600);
    expect(currency.format(1000, 'NGN')).toContain('16,000');
  });

  it('keeps the built-in rates when the API is unreachable', async () => {
    const loaded = currency.loadRates();
    backend.expectOne('/api/v1/fx-rates').error(new ProgressEvent('offline'));
    await loaded;

    expect(currency.rate('NGN')).toBe(1550);
  });

  it("adopts a signed-in shopper's preferred currency", () => {
    user.set({ id: 'u', email: 'a@oreel.test', displayName: 'Ada', handle: 'ada', preferredCurrency: 'GBP', roles: [] });
    TestBed.tick();

    expect(currency.currency()).toBe('GBP');
  });
});
