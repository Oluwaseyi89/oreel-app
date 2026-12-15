import { inject } from '@angular/core';
import { CurrencyService } from '../services/currency.service';
import { PickRepository, ProductRepository } from './repositories';

/**
 * Loads what every screen needs (catalog, picks, exchange rates) before the first render, on the
 * server and, via the HTTP transfer cache, without refetching in the browser. A failure leaves that
 * part empty rather than taking the whole app down.
 */
export async function loadStorefront(): Promise<void> {
  const loads = [inject(ProductRepository).load(), inject(PickRepository).load(), inject(CurrencyService).loadRates()];
  const results = await Promise.allSettled(loads);
  for (const result of results) {
    if (result.status === 'rejected') console.error('Storefront data failed to load', result.reason);
  }
}
