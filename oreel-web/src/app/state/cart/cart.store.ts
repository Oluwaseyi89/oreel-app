import { Injectable, computed, inject } from '@angular/core';
import { Product } from '../../core/models/catalog.models';
import { unitPriceCents } from '../../core/models/pricing';
import { ProductRepository } from '../../core/data/repositories';
import { persistedSignal } from '../../core/storage/persisted-signal';

export interface CartItem {
  productId: string;
  colorIndex: number;
  size: string;
  qty: number;
}

export interface CartLine extends CartItem {
  key: string;
  product: Product;
  lineCents: number;
}

const STORAGE_KEY = 'oreel-cart';
const FREE_SHIPPING_CENTS = 50000;
const SHIPPING_CENTS = 1500;

const isCartItem = (v: unknown): v is CartItem =>
  !!v &&
  typeof (v as CartItem).productId === 'string' &&
  typeof (v as CartItem).colorIndex === 'number' &&
  typeof (v as CartItem).size === 'string' &&
  typeof (v as CartItem).qty === 'number';

const keyOf = (i: CartItem) => `${i.productId}|${i.colorIndex}|${i.size}`;

/**
 * Signal-based cart slice. Persists through KeyValueStorage for now; once oreel-api's cart module
 * lands this syncs with the server-side cart and its inventory soft-hold TTL.
 */
@Injectable({ providedIn: 'root' })
export class CartStore {
  private readonly products = inject(ProductRepository);
  private readonly items = persistedSignal<CartItem[]>(STORAGE_KEY, [], (v) =>
    Array.isArray(v) ? v.filter(isCartItem) : null,
  );

  readonly lines = computed<CartLine[]>(() =>
    this.items()
      .map((i) => {
        const product = this.products.byId(i.productId);
        return product ? { ...i, key: keyOf(i), product, lineCents: unitPriceCents(product, i.size) * i.qty } : null;
      })
      .filter((l): l is CartLine => !!l),
  );

  readonly count = computed(() => this.items().reduce((n, i) => n + i.qty, 0));
  readonly subtotalCents = computed(() => this.lines().reduce((n, l) => n + l.lineCents, 0));
  readonly shippingCents = computed(() =>
    this.subtotalCents() === 0 || this.subtotalCents() >= FREE_SHIPPING_CENTS ? 0 : SHIPPING_CENTS,
  );
  readonly totalCents = computed(() => this.subtotalCents() + this.shippingCents());
  readonly freeShippingRemainingCents = computed(() => Math.max(0, FREE_SHIPPING_CENTS - this.subtotalCents()));
  readonly freeShippingProgress = computed(() => Math.min(1, this.subtotalCents() / FREE_SHIPPING_CENTS));

  add(item: Omit<CartItem, 'qty'>, qty = 1): void {
    const key = keyOf({ ...item, qty });
    this.items.update((list) => {
      const existing = list.find((i) => keyOf(i) === key);
      return existing
        ? list.map((i) => (keyOf(i) === key ? { ...i, qty: Math.min(10, i.qty + qty) } : i))
        : [...list, { ...item, qty }];
    });
  }

  setQty(key: string, qty: number): void {
    if (qty <= 0) return this.remove(key);
    this.items.update((list) => list.map((i) => (keyOf(i) === key ? { ...i, qty: Math.min(10, qty) } : i)));
  }

  remove(key: string): void {
    this.items.update((list) => list.filter((i) => keyOf(i) !== key));
  }

  clear(): void {
    this.items.set([]);
  }
}
