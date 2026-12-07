import { Injectable, computed } from '@angular/core';
import { persistedSignal } from '../../core/storage/persisted-signal';

interface SavedState {
  products: string[];
  picks: string[];
}

const isStringArray = (v: unknown): v is string[] => Array.isArray(v) && v.every((x) => typeof x === 'string');

const parseSaved = (v: unknown): SavedState | null => {
  const s = v as Partial<SavedState> | null;
  return s && isStringArray(s.products) && isStringArray(s.picks) ? { products: s.products, picks: s.picks } : null;
};

const toggleIn = (list: string[], id: string): string[] =>
  list.includes(id) ? list.filter((x) => x !== id) : [id, ...list];

/**
 * Hearted products (wishlist) and saved Picks boards. Local-only until
 * oreel-api's Social module ships (Plan.md Phase 2).
 */
@Injectable({ providedIn: 'root' })
export class SavedStore {
  private readonly state = persistedSignal<SavedState>('oreel-saved', { products: [], picks: [] }, parseSaved);

  readonly productIds = computed(() => this.state().products);
  readonly pickIds = computed(() => this.state().picks);
  readonly productCount = computed(() => this.state().products.length);

  isProductSaved(id: string): boolean {
    return this.state().products.includes(id);
  }

  isPickSaved(id: string): boolean {
    return this.state().picks.includes(id);
  }

  /** Returns true if the product is now saved. */
  toggleProduct(id: string): boolean {
    this.state.update((s) => ({ ...s, products: toggleIn(s.products, id) }));
    return this.isProductSaved(id);
  }

  /** Returns true if the pick is now saved. */
  togglePick(id: string): boolean {
    this.state.update((s) => ({ ...s, picks: toggleIn(s.picks, id) }));
    return this.isPickSaved(id);
  }
}
