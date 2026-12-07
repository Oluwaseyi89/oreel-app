import { Injectable } from '@angular/core';
import { persistedSignal } from '../storage/persisted-signal';

export type CurrencyCode = 'USD' | 'NGN' | 'EUR' | 'GBP';

export interface CurrencyInfo {
  code: CurrencyCode;
  label: string;
  /** Units of this currency per 1 USD. Static until oreel-api's FX-rate sync lands (Plan.md §3.6). */
  rate: number;
  locale: string;
}

export const CURRENCIES: readonly CurrencyInfo[] = [
  { code: 'USD', label: 'US Dollar', rate: 1, locale: 'en-US' },
  { code: 'NGN', label: 'Nigerian Naira', rate: 1550, locale: 'en-NG' },
  { code: 'EUR', label: 'Euro', rate: 0.92, locale: 'de-DE' },
  { code: 'GBP', label: 'British Pound', rate: 0.79, locale: 'en-GB' },
];

const findCurrency = (code: unknown) => CURRENCIES.find((c) => c.code === code);

/** Converts canonical USD-cent prices to the shopper's display currency. */
@Injectable({ providedIn: 'root' })
export class CurrencyService {
  private readonly selected = persistedSignal<CurrencyCode>('oreel-currency', 'USD', (v) => findCurrency(v)?.code ?? null);

  readonly currency = this.selected.asReadonly();

  set(code: CurrencyCode): void {
    this.selected.set(code);
  }

  format(usdCents: number, code: CurrencyCode = this.selected()): string {
    const info = findCurrency(code) ?? CURRENCIES[0];
    return new Intl.NumberFormat(info.locale, {
      style: 'currency',
      currency: info.code,
      maximumFractionDigits: info.code === 'NGN' ? 0 : 2,
      minimumFractionDigits: 0,
    }).format((usdCents / 100) * info.rate);
  }
}
