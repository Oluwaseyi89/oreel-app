import { isPlatformBrowser } from '@angular/common';
import { Injectable, PLATFORM_ID, computed, effect, inject, signal, untracked } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CartDto } from '../../core/api/api.models';
import { CartApi } from '../../core/api/cart.api';
import { AuthService } from '../../core/auth/auth.service';
import { ProductRepository } from '../../core/data/repositories';
import { Product } from '../../core/models/catalog.models';
import { findVariant } from '../../core/models/pricing';
import { KeyValueStorage } from '../../core/storage/key-value-storage';

export interface CartItem {
  productId: string;
  colorIndex: number;
  size: string;
}

export interface CartLine extends CartItem {
  /** The variant id: one line per colour/size. */
  key: string;
  qty: number;
  product: Product;
  lineCents: number;
  inStock: boolean;
}

/** Remembers which anonymous bag is this browser's until the shopper signs in and claims it. */
const GUEST_CART_KEY = 'oreel-guest-cart';
const MAX_QTY = 10;

/**
 * The shopper's bag, kept on oreel-api so prices, stock and shipping are always the server's.
 * Guests get an anonymous bag; signing in claims it into the shopper's own bag.
 */
@Injectable({ providedIn: 'root' })
export class CartStore {
  private readonly api = inject(CartApi);
  private readonly products = inject(ProductRepository);
  private readonly auth = inject(AuthService);
  private readonly storage = inject(KeyValueStorage);
  private readonly cart = signal<CartDto | null>(null);

  readonly id = computed(() => this.cart()?.id ?? null);

  readonly lines = computed<CartLine[]>(() =>
    (this.cart()?.lines ?? []).flatMap((l) => {
      const product = this.products.byId(l.productSlug);
      if (!product) return [];
      const colorIndex = Math.max(0, product.colors.findIndex((c) => c.name === l.color));
      return [{ key: l.variantId, productId: l.productSlug, colorIndex, size: l.size, qty: l.quantity, product, lineCents: l.lineTotalCents, inStock: l.inStock }];
    }),
  );

  readonly count = computed(() => this.cart()?.itemCount ?? 0);
  readonly subtotalCents = computed(() => this.cart()?.subtotalCents ?? 0);
  readonly shippingCents = computed(() => this.cart()?.shippingCents ?? 0);
  readonly totalCents = computed(() => this.cart()?.totalCents ?? 0);
  readonly freeShippingRemainingCents = computed(() => this.cart()?.freeShippingRemainingCents ?? 0);
  readonly freeShippingProgress = computed(() => {
    const threshold = this.cart()?.freeShippingThresholdCents ?? 0;
    return threshold > 0 ? Math.min(1, this.subtotalCents() / threshold) : 0;
  });

  constructor() {
    if (!isPlatformBrowser(inject(PLATFORM_ID))) return;
    const userId = computed(() => this.auth.user()?.id ?? null);
    effect(() => {
      if (!this.auth.ready()) return;
      const id = userId();
      untracked(() => void this.sync(id));
    });
  }

  /** Adds the chosen colour/size; rejects if the product doesn't offer it or the API refuses. */
  async add(item: CartItem, qty = 1): Promise<void> {
    const product = this.products.byId(item.productId);
    const variant = product && findVariant(product, item.colorIndex, item.size);
    if (!variant) throw new Error('That option is not available.');

    const cartId = this.id() ?? (await this.createCart());
    const current = this.cart()?.lines.find((l) => l.variantId === variant.id)?.quantity ?? 0;
    await this.setLine(cartId, variant.id, current + qty);
  }

  /** Sets a line's quantity; zero removes it. */
  async setQty(key: string, qty: number): Promise<void> {
    const cartId = this.id();
    if (cartId) await this.setLine(cartId, key, qty);
  }

  remove(key: string): Promise<void> {
    return this.setQty(key, 0);
  }

  /** Re-reads the bag, e.g. after checkout empties it. */
  reload(): Promise<void> {
    return this.sync(this.auth.user()?.id ?? null);
  }

  private async setLine(cartId: string, variantId: string, qty: number): Promise<void> {
    this.cart.set(await firstValueFrom(this.api.setLine(cartId, variantId, Math.max(0, Math.min(MAX_QTY, qty)))));
  }

  private async createCart(): Promise<string> {
    if (this.auth.isSignedIn()) {
      const mine = await firstValueFrom(this.api.mine());
      this.cart.set(mine);
      return mine.id;
    }

    const created = await firstValueFrom(this.api.create());
    this.storage.set(GUEST_CART_KEY, created.id);
    this.cart.set(created);
    return created.id;
  }

  private async sync(userId: string | null): Promise<void> {
    const guestId = this.storage.get(GUEST_CART_KEY);
    if (userId) {
      if (guestId) {
        this.storage.remove(GUEST_CART_KEY);
        try {
          this.cart.set(await firstValueFrom(this.api.claim(guestId)));
          return;
        } catch {
          /* the guest bag expired or belongs to someone else: fall back to the shopper's own */
        }
      }
      this.cart.set(await firstValueFrom(this.api.mine()).catch(() => null));
      return;
    }

    if (!guestId) {
      this.cart.set(null);
      return;
    }

    try {
      this.cart.set(await firstValueFrom(this.api.get(guestId)));
    } catch {
      this.storage.remove(GUEST_CART_KEY);
      this.cart.set(null);
    }
  }
}
