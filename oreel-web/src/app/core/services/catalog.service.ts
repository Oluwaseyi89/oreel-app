import { Injectable, inject } from '@angular/core';
import { ProductRepository } from '../data/repositories';
import { Category, CategorySlug, Department, DepartmentSlug, Product } from '../models/catalog.models';
import { fromPriceCents } from '../models/pricing';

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
  'price-asc': { label: 'Price: low to high', apply: (list) => [...list].sort((a, b) => fromPriceCents(a) - fromPriceCents(b)) },
  'price-desc': { label: 'Price: high to low', apply: (list) => [...list].sort((a, b) => fromPriceCents(b) - fromPriceCents(a)) },
} satisfies Record<string, SortStrategy>;

export type SortKey = keyof typeof SORT_STRATEGIES;

export const isSortKey = (v: unknown): v is SortKey => typeof v === 'string' && v in SORT_STRATEGIES;

export interface ProductQuery {
  q?: string;
  department?: DepartmentSlug | null;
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

  departments(): readonly Department[] {
    return this.products.departments();
  }

  department(slug: string | null | undefined): Department | undefined {
    return this.products.departments().find((d) => d.slug === slug);
  }

  categories(department?: DepartmentSlug | null): readonly Category[] {
    const all = this.products.categories();
    return department ? all.filter((c) => c.department === department) : all;
  }

  category(slug: string | null | undefined): Category | undefined {
    return this.products.categories().find((c) => c.slug === slug);
  }

  /** The department a product belongs to — the source of its labels and returns policy. */
  departmentOf(product: Product): Department | undefined {
    return this.department(this.category(product.category)?.department);
  }

  product(id: string): Product | undefined {
    return this.products.byId(id);
  }

  productsFor(ids: readonly string[]): Product[] {
    return ids.map((id) => this.products.byId(id)).filter((p): p is Product => !!p);
  }

  newArrivals(department?: DepartmentSlug): Product[] {
    return this.search({ department, sort: 'recommended' }).filter((p) => p.badge === 'New');
  }

  related(product: Product, limit = 4): Product[] {
    const dept = this.category(product.category)?.department;
    const rest = this.products.all().filter((p) => p.id !== product.id);
    const rank = (p: Product) =>
      p.category === product.category ? 0 : this.category(p.category)?.department === dept ? 1 : 2;
    return [...rest].sort((a, b) => rank(a) - rank(b)).slice(0, limit);
  }

  search({ q = '', department = null, category = null, sort = 'recommended' }: ProductQuery): Product[] {
    const term = q.trim().toLowerCase();
    const matches = this.products.all().filter((p) => {
      const cat = this.category(p.category);
      if (department && cat?.department !== department) return false;
      if (category && p.category !== category) return false;
      return !term || this.searchableText(p, cat).includes(term);
    });
    return SORT_STRATEGIES[sort].apply(matches);
  }

  private searchableText(p: Product, cat: Category | undefined): string {
    return [p.name, p.brand, cat?.label, cat?.department, ...p.colors.map((c) => c.name)].join(' ').toLowerCase();
  }
}
