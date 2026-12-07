import { Injectable, inject } from '@angular/core';
import { ProductRepository } from '../data/repositories';
import { CategorySlug, Product } from '../models/catalog.models';

export interface SortStrategy {
  label: string;
  apply(products: readonly Product[]): Product[];
}

/**
 * Sort options as strategies: add a new sort by adding an entry here,
 * without touching the query logic below (open/closed).
 */
export const SORT_STRATEGIES = {
  recommended: { label: 'Recommended', apply: (list) => [...list] },
  newest: {
    label: 'New in',
    apply: (list) => [...list.filter((p) => p.badge === 'New'), ...list.filter((p) => p.badge !== 'New')],
  },
  'price-asc': { label: 'Price: low to high', apply: (list) => [...list].sort((a, b) => a.priceCents - b.priceCents) },
  'price-desc': { label: 'Price: high to low', apply: (list) => [...list].sort((a, b) => b.priceCents - a.priceCents) },
} satisfies Record<string, SortStrategy>;

export type SortKey = keyof typeof SORT_STRATEGIES;

export const isSortKey = (v: unknown): v is SortKey => typeof v === 'string' && v in SORT_STRATEGIES;

export interface ProductQuery {
  q?: string;
  category?: CategorySlug | null;
  sort?: SortKey;
}

/**
 * Catalog use-cases (search, filtering, related items). Data access is
 * delegated to ProductRepository, so this class only holds query rules.
 */
@Injectable({ providedIn: 'root' })
export class CatalogService {
  private readonly products = inject(ProductRepository);

  categories() {
    return this.products.categories();
  }

  product(id: string): Product | undefined {
    return this.products.byId(id);
  }

  productsFor(ids: readonly string[]): Product[] {
    return ids.map((id) => this.products.byId(id)).filter((p): p is Product => !!p);
  }

  newArrivals(): Product[] {
    return this.products.all().filter((p) => p.badge === 'New');
  }

  related(product: Product, limit = 4): Product[] {
    const rest = this.products.all().filter((p) => p.id !== product.id);
    const same = rest.filter((p) => p.category === product.category);
    const others = rest.filter((p) => p.category !== product.category);
    return [...same, ...others].slice(0, limit);
  }

  search({ q = '', category = null, sort = 'recommended' }: ProductQuery): Product[] {
    const term = q.trim().toLowerCase();
    const matches = this.products.all().filter((p) => {
      if (category && p.category !== category) return false;
      return !term || searchableText(p).includes(term);
    });
    return SORT_STRATEGIES[sort].apply(matches);
  }
}

function searchableText(p: Product): string {
  return `${p.name} ${p.brand} ${p.category} ${p.colors.map((c) => c.name).join(' ')}`.toLowerCase();
}
