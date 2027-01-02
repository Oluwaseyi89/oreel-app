import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CurrencyService } from '../../core/services/currency.service';
import { CartStore } from './cart.store';
import { CheckoutService, paymentDestination } from './checkout.service';

const address = { fullName: 'Ada Obi', phone: '+2348000000000', line1: '1 Marina', city: 'Lagos', country: 'NG' };

describe('CheckoutService', () => {
  let checkout: CheckoutService;
  let backend: HttpTestingController;
  let reloads = 0;

  beforeEach(() => {
    reloads = 0;
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: CartStore, useValue: { id: () => 'cart-1', reload: () => (reloads++, Promise.resolve()) } },
        { provide: CurrencyService, useValue: { currency: () => 'NGN' } },
      ],
    });
    checkout = TestBed.inject(CheckoutService);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('places the order for the current bag in the display currency, then refreshes the bag', async () => {
    const placed = checkout.placeOrder(address, 'card');

    const req = backend.expectOne({ method: 'POST', url: '/api/v1/checkout' });
    expect(req.request.body).toEqual({ cartId: 'cart-1', shippingAddress: address, currency: 'NGN', paymentMethod: 'card' });
    req.flush({ order: { number: 'OR1' }, payment: { paymentId: 'p', provider: 'sandbox', reference: 'sbx_1', redirectUrl: null } });

    expect((await placed).order.number).toBe('OR1');
    expect(reloads).toBe(1);
  });

  it('completes sandbox payments the way the provider would', async () => {
    const approved = checkout.completeSandboxPayment('sbx_1', true);
    backend.expectOne({ method: 'POST', url: '/api/v1/payments/sandbox/sbx_1/Succeeded' }).flush(null);
    await approved;

    const declined = checkout.completeSandboxPayment('sbx_1', false);
    backend.expectOne({ method: 'POST', url: '/api/v1/payments/sandbox/sbx_1/Failed' }).flush(null);
    await declined;
  });
});

describe('paymentDestination', () => {
  const origin = 'http://localhost:4200';

  it('stays in the app for same-origin payment pages', () => {
    expect(paymentDestination('http://localhost:4200/checkout/sandbox/sbx_1', origin)).toEqual({ kind: 'internal', path: '/checkout/sandbox/sbx_1' });
  });

  it("leaves for the provider's hosted page", () => {
    expect(paymentDestination('https://checkout.paystack.com/abc', origin)).toEqual({ kind: 'external', url: 'https://checkout.paystack.com/abc' });
  });

  it('goes to the order when there is nothing to pay on another page', () => {
    expect(paymentDestination(null, origin)).toEqual({ kind: 'none' });
  });
});
