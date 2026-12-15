import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { CurrencyService } from '../../../core/services/currency.service';
import { CartStore } from '../../../state/cart/cart.store';
import { CheckoutService } from '../../../state/cart/checkout.service';
import { CheckoutPage } from './checkout-page';

describe('CheckoutPage', () => {
  const setup = (placeOrder: () => Promise<unknown>) => {
    const orders: unknown[][] = [];
    TestBed.configureTestingModule({
      imports: [CheckoutPage],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap({ payment: 'crypto' }) } } },
        { provide: AuthService, useValue: { user: signal({ displayName: 'Ada Obi' }) } },
        {
          provide: CartStore,
          useValue: { lines: signal([{ key: 'v' }]), count: signal(1), subtotalCents: signal(19500), shippingCents: signal(1500), totalCents: signal(21000) },
        },
        { provide: CurrencyService, useValue: { currency: () => 'NGN', format: (cents: number) => `${cents}` } },
        { provide: CheckoutService, useValue: { placeOrder: (...args: unknown[]) => (orders.push(args), placeOrder()) } },
      ],
    });
    const navigated: string[] = [];
    TestBed.inject(Router).navigateByUrl = ((url: string) => (navigated.push(url), Promise.resolve(true))) as Router['navigateByUrl'];
    const fixture = TestBed.createComponent(CheckoutPage);
    fixture.detectChanges();
    return { fixture, orders, navigated, el: fixture.nativeElement as HTMLElement };
  };

  const fill = (el: HTMLElement, values: Record<string, string>) => {
    for (const [name, value] of Object.entries(values)) {
      const input = el.querySelector<HTMLInputElement | HTMLSelectElement>(`[name="${name}"]`)!;
      input.value = value;
      input.dispatchEvent(new Event(input instanceof HTMLSelectElement ? 'change' : 'input'));
    }
  };

  const address = { phone: '+2348000000000', line1: '1 Marina', city: 'Lagos', country: 'NG' };

  it('prefills the name and places the order with the chosen payment method', async () => {
    const { fixture, orders, navigated, el } = setup(() =>
      Promise.resolve({
        order: { number: 'OR1' },
        payment: { reference: 'sbx_1', provider: 'sandbox', redirectUrl: `${location.origin}/checkout/sandbox/sbx_1` },
      }),
    );

    fill(el, address);
    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(orders).toEqual([[expect.objectContaining({ fullName: 'Ada Obi', ...address }), 'crypto']]);
    expect(navigated).toEqual(['/checkout/sandbox/sbx_1?order=OR1']);
  });

  it('goes straight to the order when there is no payment page', async () => {
    const { fixture, navigated, el } = setup(() =>
      Promise.resolve({ order: { number: 'OR2' }, payment: { reference: 'r', provider: 'x', redirectUrl: null } }),
    );

    fill(el, address);
    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(navigated).toEqual(['/orders?placed=OR2']);
  });

  it('requires an address', async () => {
    const { fixture, orders, el } = setup(() => Promise.resolve({}));

    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(orders).toEqual([]);
  });

  it("explains why the API refused the order (e.g. perfume can't ship there)", async () => {
    const refusal = new HttpErrorResponse({ status: 400, error: { code: 'orders.shipping.hazmat_restricted', detail: 'Fragrance cannot ship to US.' } });
    const { fixture, el } = setup(() => Promise.reject(refusal));

    fill(el, { ...address, country: 'US' });
    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    fixture.detectChanges();

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('Fragrance cannot ship to US.');
  });
});
