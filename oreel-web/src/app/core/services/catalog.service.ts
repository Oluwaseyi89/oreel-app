import { Injectable } from '@angular/core';
import { CATEGORIES, ORDERS, PICKS, PRODUCTS } from '../data/mock-catalog';
import { CategorySlug, Order, Pick, Product } from '../models/catalog.models';

export type SortKey = 'recommended' | 'newest' | 'price-asc' | 'price-desc';

export interface ProductQuery {
  q?: string;
  category?: CategorySlug | null;
  sort?: SortKey;
}

/**
 * Read access to the catalog. Backed by the mock data set today; the method
 * signatures are the seam where oreel-api's browse endpoints plug in.
 */
@Injectable({ providedIn: 'root' })
export class CatalogService {
  readonly categories = CATEGORIES;
  readonly products = PRODUCTS;
  readonly picks = PICKS;
  readonly orders = ORDERS;

  product(id: string): Product | undefined {
    return PRODUCTS.find((p) => p.id === id);
  }

  pick(id: string): Pick | undefined {
    return PICKS.find((p) => p.id === id);
  }

  order(id: string): Order | undefined {
    return ORDERS.find((o) => o.id === id);
  }

  productsFor(ids: string[]): Product[] {
    return ids.map((id) => this.product(id)).filter((p): p is Product => !!p);
  }

  newArrivals(): Product[] {
    return PRODUCTS.filter((p) => p.badge === 'New');
  }

  related(product: Product, limit = 4): Product[] {
    const same = PRODUCTS.filter((p) => p.id !== product.id && p.category === product.category);
    const others = PRODUCTS.filter((p) => p.id !== product.id && p.category !== product.category);
    return [...same, ...others].slice(0, limit);
  }

  search({ q = '', category = null, sort = 'recommended' }: ProductQuery): Product[] {
    const term = q.trim().toLowerCase();
    let list = PRODUCTS.filter((p) => {
      if (category && p.category !== category) return false;
      if (!term) return true;
      return `${p.name} ${p.brand} ${p.category} ${p.colors.map((c) => c.name).join(' ')}`
        .toLowerCase()
        .includes(term);
    });

    switch (sort) {
      case 'newest':
        list = [...list.filter((p) => p.badge === 'New'), ...list.filter((p) => p.badge !== 'New')];
        break;
      case 'price-asc':
        list = [...list].sort((a, b) => a.priceCents - b.priceCents);
        break;
      case 'price-desc':
        list = [...list].sort((a, b) => b.priceCents - a.priceCents);
        break;
    }
    return list;
  }
}
