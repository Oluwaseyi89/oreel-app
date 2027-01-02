import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CheckoutResult, ShippingAddress } from '../../core/api/api.models';
import { PaymentMethod } from '../../core/models/catalog.models';
import { CurrencyService } from '../../core/services/currency.service';
import { CartStore } from './cart.store';
import { apiPath } from '../../core/api/api-paths';

export type PaymentDestination = { kind: 'internal'; path: string } | { kind: 'external'; url: string } | { kind: 'none' };

/**
 * Where to send the shopper after checkout: the app's own page (sandbox payments), the provider's
 * hosted page (e.g. Paystack), or straight to the order when nothing is left to pay.
 */
export function paymentDestination(redirectUrl: string | null, origin: string): PaymentDestination {
  if (!redirectUrl) return { kind: 'none' };
  const url = new URL(redirectUrl, origin);
  return url.origin === origin ? { kind: 'internal', path: `${url.pathname}${url.search}` } : { kind: 'external', url: url.href };
}

/** Turns the bag into an order and hands payment to the provider. */
@Injectable({ providedIn: 'root' })
export class CheckoutService {
  private readonly http = inject(HttpClient);
  private readonly cart = inject(CartStore);
  private readonly currency = inject(CurrencyService);

  /** Charges in the shopper's display currency; the server re-prices everything. */
  async placeOrder(shippingAddress: ShippingAddress, paymentMethod: PaymentMethod): Promise<CheckoutResult> {
    const result = await firstValueFrom(
      this.http.post<CheckoutResult>(apiPath('checkout'), {
        cartId: this.cart.id(),
        shippingAddress,
        currency: this.currency.currency(),
        paymentMethod,
      }),
    );
    await this.cart.reload();
    return result;
  }

  /** Development only: settles a sandbox payment as the provider's webhook would. */
  async completeSandboxPayment(reference: string, approve: boolean): Promise<void> {
    await firstValueFrom(this.http.post(apiPath(`payments/sandbox/${reference}/${approve ? 'Succeeded' : 'Failed'}`), null));
  }
}
