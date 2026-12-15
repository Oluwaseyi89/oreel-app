import { TestBed } from '@angular/core/testing';
import { CurrencyService } from '../services/currency.service';
import { PickRepository, ProductRepository } from './repositories';
import { loadStorefront } from './storefront.initializer';

describe('loadStorefront', () => {
  it('loads catalog, picks and exchange rates together, and never fails the app', async () => {
    const calls: string[] = [];
    TestBed.configureTestingModule({
      providers: [
        { provide: ProductRepository, useValue: { load: () => (calls.push('products'), Promise.reject(new Error('api down'))) } },
        { provide: PickRepository, useValue: { load: () => (calls.push('picks'), Promise.resolve()) } },
        { provide: CurrencyService, useValue: { loadRates: () => (calls.push('rates'), Promise.resolve()) } },
      ],
    });

    await expect(TestBed.runInInjectionContext(() => loadStorefront())).resolves.toBeUndefined();

    expect(calls.sort()).toEqual(['picks', 'products', 'rates']);
  });
});
