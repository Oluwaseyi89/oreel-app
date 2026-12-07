import { Injectable, afterNextRender, computed, effect, signal } from '@angular/core';

const STORAGE_KEY = 'oreel-saved';

interface SavedState {
  products: string[];
  picks: string[];
}

/**
 * Hearted products (wishlist) and saved Picks boards. Local-only until
 * oreel-api's Social module ships (Plan.md Phase 2).
 */
@Injectable({ providedIn: 'root' })
export class SavedStore {
  private readonly state = signal<SavedState>({ products: [], picks: [] });
  /** Stored state is loaded after hydration so the SSR markup and first client render match. */
  private readonly loaded = signal(false);

  readonly productIds = computed(() => this.state().products);
  readonly pickIds = computed(() => this.state().picks);
  readonly productCount = computed(() => this.state().products.length);

  constructor() {
    afterNextRender(() => {
      this.state.set(this.readStored());
      this.loaded.set(true);
    });

    effect(() => {
      const s = this.state();
      if (!this.loaded()) return;
      try {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(s));
      } catch {
        /* ignore */
      }
    });
  }

  isProductSaved(id: string): boolean {
    return this.state().products.includes(id);
  }

  isPickSaved(id: string): boolean {
    return this.state().picks.includes(id);
  }

  /** Returns true if the product is now saved. */
  toggleProduct(id: string): boolean {
    const saved = !this.isProductSaved(id);
    this.state.update((s) => ({
      ...s,
      products: saved ? [id, ...s.products] : s.products.filter((p) => p !== id),
    }));
    return saved;
  }

  togglePick(id: string): boolean {
    const saved = !this.isPickSaved(id);
    this.state.update((s) => ({
      ...s,
      picks: saved ? [id, ...s.picks] : s.picks.filter((p) => p !== id),
    }));
    return saved;
  }

  private readStored(): SavedState {
    const empty: SavedState = { products: [], picks: [] };
    try {
      const parsed = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null');
      return parsed && Array.isArray(parsed.products) && Array.isArray(parsed.picks) ? parsed : empty;
    } catch {
      return empty;
    }
  }
}
