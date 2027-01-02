import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { CartDto, CartLineDto } from '../../core/api/api.models';
import { AuthService, UserProfile } from '../../core/auth/auth.service';
import { ProductRepository } from '../../core/data/repositories';
import { Product } from '../../core/models/catalog.models';
import { KeyValueStorage, MemoryKeyValueStorage } from '../../core/storage/key-value-storage';
import { CartStore } from './cart.store';

const knit: Product = {
  id: 'ribbed-merino-knit',
  name: 'Fine-rib merino knit',
  brand: 'Halden',
  category: 'tops',
  silhouette: 'top',
  priceCents: 19500,
  colors: [{ name: 'Merlot', hex: '#7A2E3A' }, { name: 'Oat', hex: '#E6D8C3' }],
  sizes: ['S', 'M'],
  description: '',
  details: [],
  rating: 0,
  reviewCount: 0,
  variants: [
    { id: 'merlot-s', color: 'Merlot', size: 'S', priceCents: 19500, compareAtCents: null, inStock: true },
    { id: 'oat-m', color: 'Oat', size: 'M', priceCents: 19500, compareAtCents: null, inStock: true },
  ],
};

const line = (variantId: string, quantity: number, color = 'Merlot', size = 'S'): CartLineDto => ({
  variantId,
  productId: 'p1',
  productSlug: 'ribbed-merino-knit',
  productName: knit.name,
  brand: knit.brand,
  color,
  size,
  quantity,
  unitPriceCents: 19500,
  compareAtCents: null,
  lineTotalCents: 19500 * quantity,
  inStock: true,
  isHazmat: false,
  department: 'fashion',
  silhouette: 'top',
  tone: '#7A2E3A',
});

const cart = (id: string, lines: CartLineDto[] = []): CartDto => {
  const subtotal = lines.reduce((n, l) => n + l.lineTotalCents, 0);
  const shipping = subtotal === 0 || subtotal >= 50000 ? 0 : 1500;
  return {
    id,
    lines,
    itemCount: lines.reduce((n, l) => n + l.quantity, 0),
    subtotalCents: subtotal,
    shippingCents: shipping,
    totalCents: subtotal + shipping,
    freeShippingThresholdCents: 50000,
    freeShippingRemainingCents: Math.max(0, 50000 - subtotal),
  };
};

const ada: UserProfile = { id: 'u1', email: 'ada@oreel.test', displayName: 'Ada', handle: 'ada', preferredCurrency: 'USD', roles: [] };

describe('CartStore', () => {
  const user = signal<UserProfile | null>(null);
  let storage: MemoryKeyValueStorage;
  let backend: HttpTestingController;

  const start = () => {
    const store = TestBed.inject(CartStore);
    TestBed.tick();
    return store;
  };
  const settle = () => new Promise((resolve) => setTimeout(resolve));

  beforeEach(() => {
    user.set(null);
    storage = new MemoryKeyValueStorage();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: KeyValueStorage, useValue: storage },
        { provide: AuthService, useValue: { user, isSignedIn: () => user() !== null, ready: signal(true) } },
        { provide: ProductRepository, useValue: { byId: (id: string) => (id === knit.id ? knit : undefined) } },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('creates a guest bag on first add and sets the chosen variant', async () => {
    const store = start();

    const added = store.add({ productId: knit.id, colorIndex: 1, size: 'M' });
    backend.expectOne({ method: 'POST', url: '/api/v1/carts' }).flush(cart('c1'));
    await settle();
    const put = backend.expectOne({ method: 'PUT', url: '/api/v1/carts/c1/lines/oat-m' });
    expect(put.request.body).toEqual({ quantity: 1 });
    put.flush(cart('c1', [line('oat-m', 1, 'Oat', 'M')]));
    await added;

    expect(storage.get('oreel-guest-cart')).toBe('c1');
    expect(store.count()).toBe(1);
    const [l] = store.lines();
    expect([l.key, l.colorIndex, l.size, l.product.id, l.lineCents]).toEqual(['oat-m', 1, 'M', knit.id, 19500]);
  });

  it('adds to the quantity already in the bag, capped at 10', async () => {
    storage.set('oreel-guest-cart', 'c1');
    const store = start();
    backend.expectOne('/api/v1/carts/c1').flush(cart('c1', [line('merlot-s', 9)]));
    await settle();

    const added = store.add({ productId: knit.id, colorIndex: 0, size: 'S' }, 3);
    backend.expectOne('/api/v1/carts/c1/lines/merlot-s').flush(cart('c1', [line('merlot-s', 10)]));
    await added;

    expect(store.count()).toBe(10);
  });

  it('forgets a guest bag the server no longer knows', async () => {
    storage.set('oreel-guest-cart', 'gone');
    const store = start();

    backend.expectOne('/api/v1/carts/gone').flush(null, { status: 404, statusText: 'Not found' });
    await settle();

    expect(storage.get('oreel-guest-cart')).toBeNull();
    expect(store.lines()).toEqual([]);
  });

  it('claims the guest bag when the shopper signs in', async () => {
    storage.set('oreel-guest-cart', 'c1');
    const store = start();
    backend.expectOne('/api/v1/carts/c1').flush(cart('c1', [line('merlot-s', 1)]));
    await settle();

    user.set(ada);
    TestBed.tick();
    backend.expectOne({ method: 'POST', url: '/api/v1/carts/c1/claim' }).flush(cart('mine', [line('merlot-s', 2)]));
    await settle();

    expect(storage.get('oreel-guest-cart')).toBeNull();
    expect(store.id()).toBe('mine');
    expect(store.count()).toBe(2);
  });

  it("loads a signed-in shopper's own bag", async () => {
    user.set(ada);
    const store = start();

    backend.expectOne('/api/v1/me/cart').flush(cart('mine', [line('merlot-s', 1)]));
    await settle();

    expect(store.subtotalCents()).toBe(19500);
    expect(store.shippingCents()).toBe(1500);
    expect(store.totalCents()).toBe(21000);
    expect(store.freeShippingRemainingCents()).toBe(30500);
  });

  it('empties the bag view when the shopper signs out', async () => {
    user.set(ada);
    const store = start();
    backend.expectOne('/api/v1/me/cart').flush(cart('mine', [line('merlot-s', 1)]));
    await settle();

    user.set(null);
    TestBed.tick();
    await settle();

    expect(store.count()).toBe(0);
  });

  it('removes a line by setting its quantity to zero', async () => {
    storage.set('oreel-guest-cart', 'c1');
    const store = start();
    backend.expectOne('/api/v1/carts/c1').flush(cart('c1', [line('merlot-s', 1)]));
    await settle();

    const removed = store.setQty('merlot-s', 0);
    const req = backend.expectOne({ method: 'PUT', url: '/api/v1/carts/c1/lines/merlot-s' });
    expect(req.request.body).toEqual({ quantity: 0 });
    req.flush(cart('c1'));
    await removed;

    expect(store.count()).toBe(0);
  });

  it('rejects options the product does not offer without calling the API', async () => {
    const store = start();

    await expect(store.add({ productId: knit.id, colorIndex: 0, size: 'M' })).rejects.toThrow();
  });
});
