import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { OrderDto } from '../../core/api/api.models';
import { OrdersStore } from './orders.store';

const dto = (number: string, status = 'Paid'): OrderDto => ({
  id: `id-${number}`,
  number,
  placedAt: '2026-12-07T09:15:00Z',
  status,
  payment: 'card',
  currency: 'NGN',
  fxRate: 1550,
  subtotalCents: 19500,
  shippingCents: 1500,
  totalCents: 21000,
  chargeTotalMinor: 32550000,
  shippingAddress: { fullName: 'Ada', phone: '+234', line1: '1 Marina', city: 'Lagos', country: 'NG' },
  lines: [
    {
      variantId: 'v',
      productId: 'p',
      productSlug: 'ribbed-merino-knit',
      productName: 'Fine-rib merino knit',
      brand: 'Halden',
      sku: 'SKU',
      color: 'Merlot',
      size: 'S',
      quantity: 1,
      unitPriceCents: 19500,
      lineTotalCents: 19500,
      department: 'fashion',
      silhouette: 'top',
      tone: '#7A2E3A',
      returnableUntil: null,
    },
  ],
  carrier: null,
  trackingNumber: null,
  canCancel: status === 'PaymentProcessing',
});

describe('OrdersStore', () => {
  let store: OrdersStore;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    store = TestBed.inject(OrdersStore);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it("loads the shopper's orders as view models", async () => {
    const loaded = store.load();
    backend.expectOne('/api/v1/orders?page=1&pageSize=50').flush({ items: [dto('OR1')], page: 1, pageSize: 50, totalCount: 1, totalPages: 1 });
    await loaded;

    const [order] = store.orders();
    expect(order.id).toBe('OR1');
    expect(order.status).toBe('Paid');
    expect(order.payment).toBe('card');
    expect(order.totalCents).toBe(21000);
    expect(order.lines[0]).toMatchObject({ productId: 'ribbed-merino-knit', color: 'Merlot', size: 'S', qty: 1, unitPriceCents: 19500 });
    expect(store.loaded()).toBe(true);
  });

  it('cancels an order and shows its new state', async () => {
    const loaded = store.load();
    backend.expectOne('/api/v1/orders?page=1&pageSize=50').flush({ items: [dto('OR1', 'PaymentProcessing')], page: 1, pageSize: 50, totalCount: 1, totalPages: 1 });
    await loaded;

    const cancelled = store.cancel('OR1');
    backend.expectOne({ method: 'POST', url: '/api/v1/orders/OR1/cancel' }).flush(dto('OR1', 'Cancelled'));
    await cancelled;

    expect(store.orders()[0].status).toBe('Cancelled');
  });
});
