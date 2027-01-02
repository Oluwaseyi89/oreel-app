import { HttpClient } from '@angular/common/http';
import { Injectable, effect, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { FxRateDto } from '../api/api.models';
import { AuthService } from '../auth/auth.service';
import { persistedSignal } from '../storage/persisted-signal';
import { apiPath } from '../api/api-paths';

export type CurrencyCode = 'USD' | 'NGN' | 'EUR' | 'GBP';

export interface CurrencyInfo {
  code: CurrencyCode;
  label: string;
  /** Fallback units per 1 USD, used until oreel-api's live rates arrive. */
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

/**
 * Converts canonical USD-cent prices to the shopper's display currency, at the rates oreel-api
 * charges at checkout. A signed-in shopper's preferred currency is adopted automatically.
 */
@Injectable({ providedIn: 'root' })
export class CurrencyService {
  private readonly http = inject(HttpClient);
  private readonly selected = persistedSignal<CurrencyCode>('oreel-currency', 'USD', (v) => findCurrency(v)?.code ?? null);
  private readonly rates = signal<Record<string, number>>(Object.fromEntries(CURRENCIES.map((c) => [c.code, c.rate])));

  readonly currency = this.selected.asReadonly();

  constructor() {
    const auth = inject(AuthService);
    effect(() => {
      const preferred = findCurrency(auth.user()?.preferredCurrency)?.code;
      if (preferred) this.selected.set(preferred);
    });
  }

  set(code: CurrencyCode): void {
    this.selected.set(code);
  }

  rate(code: CurrencyCode): number {
    return this.rates()[code] ?? findCurrency(code)?.rate ?? 1;
  }

  /** Fetches live rates; the built-in fallbacks stay if the API is unreachable. */
  async loadRates(): Promise<void> {
    try {
      const live = await firstValueFrom(this.http.get<FxRateDto[]>(apiPath('fx-rates')));
      this.rates.update((current) => ({ ...current, ...Object.fromEntries(live.map((r) => [r.currency, r.ratePerUsd])) }));
    } catch {
      /* keep fallback rates */
    }
  }

  format(usdCents: number, code: CurrencyCode = this.selected()): string {
    const info = findCurrency(code) ?? CURRENCIES[0];
    return new Intl.NumberFormat(info.locale, {
      style: 'currency',
      currency: info.code,
      maximumFractionDigits: info.code === 'NGN' ? 0 : 2,
      minimumFractionDigits: 0,
    }).format((usdCents / 100) * this.rate(info.code));
  }
}
