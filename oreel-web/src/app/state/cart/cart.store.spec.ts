import { TestBed } from '@angular/core/testing';
import { KeyValueStorage, MemoryKeyValueStorage } from '../../core/storage/key-value-storage';
import { CartStore } from './cart.store';

describe('CartStore', () => {
  let cart: CartStore;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [{ provide: KeyValueStorage, useClass: MemoryKeyValueStorage }],
    });
    cart = TestBed.inject(CartStore);
  });

  it('merges identical items and totals the bag', () => {
    cart.add({ productId: 'ribbed-merino-knit', colorIndex: 0, size: 'S' });
    cart.add({ productId: 'ribbed-merino-knit', colorIndex: 0, size: 'S' });
    expect(cart.lines().length).toBe(1);
    expect(cart.count()).toBe(2);
    expect(cart.subtotalCents()).toBe(39000);
  });

  it('keeps different sizes as separate lines', () => {
    cart.add({ productId: 'ribbed-merino-knit', colorIndex: 0, size: 'S' });
    cart.add({ productId: 'ribbed-merino-knit', colorIndex: 0, size: 'M' });
    expect(cart.lines().length).toBe(2);
  });

  it('charges shipping below the free threshold only', () => {
    cart.add({ productId: 'ribbed-merino-knit', colorIndex: 0, size: 'S' });
    expect(cart.shippingCents()).toBe(1500);
    cart.add({ productId: 'wool-wrap-coat', colorIndex: 0, size: 'M' });
    expect(cart.shippingCents()).toBe(0);
  });

  it('charges the selected size price for variably priced items', () => {
    cart.add({ productId: 'oud-rose-parfum', colorIndex: 0, size: '100 ml' });
    cart.add({ productId: 'oud-rose-parfum', colorIndex: 0, size: '30 ml' });
    expect(cart.subtotalCents()).toBe(21000 + 9500);
  });

  it('removes a line when quantity drops to zero', () => {
    cart.add({ productId: 'woven-tote', colorIndex: 0, size: 'One size' });
    cart.setQty(cart.lines()[0].key, 0);
    expect(cart.count()).toBe(0);
  });
});
