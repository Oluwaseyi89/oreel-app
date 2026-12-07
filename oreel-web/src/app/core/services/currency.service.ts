import { Injectable, afterNextRender, signal } from '@angular/core';

export type CurrencyCode = 'USD' | 'NGN' | 'EUR' | 'GBP';

interface CurrencyInfo {
  code: CurrencyCode;
  label: string;
  /** Units of this currency per 1 USD. Static until oreel-api's FX-rate sync lands (Plan.md §3.6). */
  rate: number;
  locale: string;
}

export const CURRENCIES: CurrencyInfo[] = [
  { code: 'USD', label: 'US Dollar', rate: 1, locale: 'en-US' },
  { code: 'NGN', label: 'Nigerian Naira', rate: 1550, locale: 'en-NG' },
  { code: 'EUR', label: 'Euro', rate: 0.92, locale: 'de-DE' },
  { code: 'GBP', label: 'British Pound', rate: 0.79, locale: 'en-GB' },
];

const STORAGE_KEY = 'oreel-currency';

/** Converts canonical USD-cent prices to the shopper's display currency. */
@Injectable({ providedIn: 'root' })
export class CurrencyService {
  readonly currency = signal<CurrencyCode>('USD');

  constructor() {
    // Loaded after hydration so SSR markup (always USD) and the first client render match.
    afterNextRender(() => this.currency.set(this.readStored()));
  }

  set(code: CurrencyCode): void {
    this.currency.set(code);
    try {
      localStorage.setItem(STORAGE_KEY, code);
    } catch {
      /* ignore */
    }
  }

  format(usdCents: number, code: CurrencyCode = this.currency()): string {
    const info = CURRENCIES.find((c) => c.code === code) ?? CURRENCIES[0];
    const amount = (usdCents / 100) * info.rate;
    return new Intl.NumberFormat(info.locale, {
      style: 'currency',
      currency: info.code,
      maximumFractionDigits: info.code === 'NGN' ? 0 : 2,
      minimumFractionDigits: 0,
    }).format(amount);
  }

  private readStored(): CurrencyCode {
    try {
      const v = localStorage.getItem(STORAGE_KEY);
      return CURRENCIES.some((c) => c.code === v) ? (v as CurrencyCode) : 'USD';
    } catch {
      return 'USD';
    }
  }
}
