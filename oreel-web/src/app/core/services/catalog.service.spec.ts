import { TestBed } from '@angular/core/testing';
import { ProductRepository } from '../data/repositories';
import { Category, Product } from '../models/catalog.models';
import { CatalogService } from './catalog.service';

const make = (id: string, over: Partial<Product> = {}): Product => ({
  id,
  name: id,
  brand: 'Test',
  category: 'dresses',
  silhouette: 'dress',
  priceCents: 1000,
  colors: [{ name: 'Rose', hex: '#f0a' }],
  sizes: ['M'],
  description: '',
  details: [],
  rating: 5,
  reviewCount: 0,
  ...over,
});

/**
 * A fake repository proves CatalogService depends only on the abstraction.
 * (Implements rather than extends, so it doesn't inherit the contract's default provider.)
 */
class FakeProductRepository implements ProductRepository {
  private readonly items = [
    make('a', { priceCents: 3000, name: 'Satin slip' }),
    make('b', { priceCents: 1000, category: 'bags', silhouette: 'bag', badge: 'New' }),
    make('c', { priceCents: 2000, brand: 'Kova' }),
  ];
  categories(): readonly Category[] {
    return [];
  }
  all(): readonly Product[] {
    return this.items;
  }
  byId(id: string): Product | undefined {
    return this.items.find((p) => p.id === id);
  }
}

describe('CatalogService', () => {
  let service: CatalogService;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [{ provide: ProductRepository, useValue: new FakeProductRepository() }] });
    service = TestBed.inject(CatalogService);
  });

  it('filters by category', () => {
    expect(service.search({ category: 'bags' }).map((p) => p.id)).toEqual(['b']);
  });

  it('matches search terms across name and brand', () => {
    expect(service.search({ q: 'satin' }).map((p) => p.id)).toEqual(['a']);
    expect(service.search({ q: 'kova' }).map((p) => p.id)).toEqual(['c']);
  });

  it('applies sort strategies', () => {
    expect(service.search({ sort: 'price-asc' }).map((p) => p.id)).toEqual(['b', 'c', 'a']);
    expect(service.search({ sort: 'price-desc' }).map((p) => p.id)).toEqual(['a', 'c', 'b']);
    expect(service.search({ sort: 'newest' })[0].id).toBe('b');
  });

  it('puts same-category items first in related', () => {
    expect(service.related(service.product('a')!).map((p) => p.id)).toEqual(['c', 'b']);
  });
});
