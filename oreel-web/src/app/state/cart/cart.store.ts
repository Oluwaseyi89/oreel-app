import { Injectable, afterNextRender, computed, effect, inject, signal } from '@angular/core';
import { Product } from '../../core/models/catalog.models';
import { CatalogService } from '../../core/services/catalog.service';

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

const keyOf = (i: CartItem) => `${i.productId}|${i.colorIndex}|${i.size}`;

/**
 * Signal-based cart slice. Persists locally for now; once oreel-api's cart module
 * lands this syncs with the server-side cart and its inventory soft-hold TTL.
 */
@Injectable({ providedIn: 'root' })
export class CartStore {
  private readonly catalog = inject(CatalogService);
  private readonly items = signal<CartItem[]>([]);
  /** Stored state is loaded after hydration so the SSR markup and first client render match. */
  private readonly loaded = signal(false);

  readonly lines = computed<CartLine[]>(() =>
    this.items()
      .map((i) => {
        const product = this.catalog.product(i.productId);
        return product ? { ...i, key: keyOf(i), product, lineCents: product.priceCents * i.qty } : null;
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

  constructor() {
    afterNextRender(() => {
      this.items.set(this.readStored());
      this.loaded.set(true);
    });

    effect(() => {
      const items = this.items();
      if (!this.loaded()) return;
      try {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(items));
      } catch {
        /* ignore */
      }
    });
  }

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

  private readStored(): CartItem[] {
    try {
      const parsed = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '[]');
      return Array.isArray(parsed) ? parsed : [];
    } catch {
      return [];
    }
  }
}
